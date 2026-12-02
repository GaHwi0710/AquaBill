import React, { useState, useCallback, useMemo, useEffect } from 'react';
import { CreditCard, AlertTriangle, Wallet, Clock } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { StatCard } from '../components/shared/StatCard';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { INITIAL_INVOICES } from '../data/mockData';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { invoiceApi, paymentApi } from '../services/api';
import { formatCurrency, formatDate } from '../utils/format';

export function DebtsPage() {
  const { showToast } = useToast();
  const [invoices, setInvoices] = useState(INITIAL_INVOICES);
  const [loading, setLoading] = useState(false);
  const [statusFilter, setStatusFilter] = useState('all');
  const [payTarget, setPayTarget] = useState(null);
  const [payAmount, setPayAmount] = useState(0);
  const [payError, setPayError] = useState('');

  useEffect(() => {
    let active = true;
    setLoading(true);
    invoiceApi
      .list()
      .then((res) => {
        if (active && Array.isArray(res.data)) setInvoices(res.data);
      })
      .catch(() => {})
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  const debtInvoices = useMemo(
    () => invoices.filter((i) => Number(i.remaining_amount) > 0 && i.status !== 'cancelled'),
    [invoices]
  );

  const totalDebt = useMemo(
    () => debtInvoices.reduce((acc, i) => acc + Number(i.remaining_amount), 0),
    [debtInvoices]
  );
  const overdueCount = useMemo(() => debtInvoices.filter((i) => i.status === 'overdue').length, [debtInvoices]);

  const filterFn = useCallback(
    (item, q) => {
      const matchQ =
        !q || item.invoice_code.toLowerCase().includes(q) || (item.customer_name || '').toLowerCase().includes(q);
      const matchS = statusFilter === 'all' || item.status === statusFilter;
      return matchQ && matchS;
    },
    [statusFilter]
  );

  const table = useDataTable(debtInvoices, { pageSize: 6, filterFn });

  const openQuickPay = (row) => {
    setPayTarget(row);
    setPayAmount(row.remaining_amount);
    setPayError('');
  };

  const handleConfirmPay = async (e) => {
    e.preventDefault();
    const val = Number(payAmount);
    if (Number.isNaN(val) || val <= 0 || val > payTarget.remaining_amount) {
      setPayError(`Số tiền phải từ 1 đ đến ${formatCurrency(payTarget.remaining_amount)}`);
      return;
    }

    try {
      await paymentApi.create({
        invoice_id: payTarget.id,
        amount: val,
        method: 'bank_transfer',
        note: 'Thu công nợ nhanh',
      });
    } catch {
      // fallback
    }

    setInvoices((prev) =>
      prev.map((i) => {
        if (i.id !== payTarget.id) return i;
        const paid = Number(i.paid_amount) + val;
        const remaining = Math.max(0, Number(i.total_amount) - paid);
        return { ...i, paid_amount: paid, remaining_amount: remaining, status: remaining === 0 ? 'paid' : 'partial' };
      })
    );
    showToast({ title: 'Thu nợ thành công', message: `Đã ghi nhận ${formatCurrency(val)} cho ${payTarget.invoice_code}` });
    setPayTarget(null);
  };

  const columns = [
    { key: 'invoice_code', label: 'Mã hóa đơn', render: (r) => <span className="font-semibold text-[#0284C7]">{r.invoice_code}</span> },
    { key: 'customer_name', label: 'Khách hàng', render: (r) => <span className="font-medium">{r.customer_name}</span> },
    { key: 'period', label: 'Kỳ' },
    { key: 'total_amount', label: 'Tổng hóa đơn', align: 'right', render: (r) => formatCurrency(r.total_amount) },
    { key: 'paid_amount', label: 'Đã thu', align: 'right', render: (r) => formatCurrency(r.paid_amount) },
    {
      key: 'remaining_amount',
      label: 'Còn nợ',
      align: 'right',
      render: (r) => <span className="font-bold text-[#DC2626]">{formatCurrency(r.remaining_amount)}</span>,
    },
    { key: 'due_date', label: 'Hạn TT', render: (r) => formatDate(r.due_date) },
    { key: 'status', label: 'Trạng thái', render: (r) => <StatusBadge status={r.status} /> },
    {
      key: 'actions',
      label: 'Thao tác',
      align: 'right',
      render: (r) => (
        <Button size="sm" variant="outline" onClick={() => openQuickPay(r)}>
          <CreditCard className="w-3.5 h-3.5" />
          Thu nợ
        </Button>
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý công nợ"
        description="Theo dõi các hóa đơn chưa thanh toán, thanh toán một phần và công nợ quá hạn theo khách hàng."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Công nợ' }]}
      />

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 mb-6">
        <StatCard title="Tổng công nợ phải thu" value={formatCurrency(totalDebt)} icon={Wallet} tone="danger" />
        <StatCard title="Hóa đơn đang nợ" value={debtInvoices.length} icon={Clock} tone="warning" />
        <StatCard title="Hóa đơn quá hạn" value={overdueCount} icon={AlertTriangle} tone="danger" />
      </div>

      <DataTable
        columns={columns}
        data={table.pagedData}
        loading={loading}
        searchValue={table.search}
        onSearchChange={table.setSearch}
        searchPlaceholder="Tìm theo mã hóa đơn hoặc khách hàng..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} className="w-48">
            <option value="all">Mọi trạng thái nợ</option>
            <option value="unpaid">Chưa thanh toán</option>
            <option value="partial">Thanh toán một phần</option>
            <option value="overdue">Quá hạn</option>
          </Select>
        }
      />

      <Modal
        open={Boolean(payTarget)}
        onClose={() => setPayTarget(null)}
        title={`Thu công nợ – ${payTarget?.invoice_code || ''}`}
        size="sm"
        footer={
          <>
            <Button variant="outline" onClick={() => setPayTarget(null)}>
              Hủy
            </Button>
            <Button onClick={handleConfirmPay}>Xác nhận thu nợ</Button>
          </>
        }
      >
        <form onSubmit={handleConfirmPay} className="space-y-4">
          <div className="p-3 rounded-lg bg-slate-50 border border-slate-200 text-xs space-y-1">
            <p className="text-[#64748B]">
              Khách hàng: <strong className="text-[#172B3A]">{payTarget?.customer_name}</strong>
            </p>
            <p className="text-[#64748B]">
              Số tiền còn nợ: <strong className="text-[#DC2626]">{formatCurrency(payTarget?.remaining_amount)}</strong>
            </p>
          </div>
          <FormField label="Số tiền thu (VNĐ)" required error={payError}>
            <Input
              type="number"
              min="1"
              value={payAmount}
              onChange={(e) => {
                setPayAmount(e.target.value);
                setPayError('');
              }}
              error={payError}
            />
          </FormField>
        </form>
      </Modal>
    </div>
  );
}
