import React, { useState, useCallback, useMemo, useEffect } from 'react';
import { CreditCard, AlertTriangle, Wallet, Clock, Download } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { StatCard } from '../components/shared/StatCard';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Badge } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { reportApi, paymentApi } from '../services/api';
import { formatCurrency, formatDate, exportRowsToCsv } from '../utils/format';

export function DebtsPage() {
  const { showToast } = useToast();
  const [debtRows, setDebtRows] = useState([]);
  const [aging, setAging] = useState({ current: 0, days1to15: 0, days16to30: 0, over30: 0 });
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [periodFilter, setPeriodFilter] = useState('all');
  const [payTarget, setPayTarget] = useState(null);
  const [payAmount, setPayAmount] = useState(0);
  const [payError, setPayError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const loadDebts = useCallback(() => {
    setLoading(true);
    setLoadError('');
    reportApi
      .analytics({ period: periodFilter })
      .then((res) => {
        setDebtRows(res.data?.debtRows || []);
        setAging(res.data?.debtAging || { current: 0, days1to15: 0, days16to30: 0, over30: 0 });
      })
      .catch((err) => setLoadError(err.message))
      .finally(() => setLoading(false));
  }, [periodFilter]);

  useEffect(() => {
    loadDebts();
  }, [loadDebts]);

  const totalDebt = useMemo(
    () => debtRows.reduce((acc, i) => acc + Number(i.remaining_amount), 0),
    [debtRows]
  );
  const overdueCount = useMemo(() => debtRows.filter((i) => i.overdue_days > 0 || i.status === 'overdue').length, [debtRows]);

  const filterFn = useCallback(
    (item, q) => {
      const matchQ =
        !q || item.invoice_code.toLowerCase().includes(q) || (item.customer_name || '').toLowerCase().includes(q);
      const matchS = statusFilter === 'all' || item.status === statusFilter;
      return matchQ && matchS;
    },
    [statusFilter]
  );

  const table = useDataTable(debtRows, { pageSize: 6, filterFn });

  const openQuickPay = (row) => {
    setPayTarget(row);
    setPayAmount(row.remaining_amount);
    setPayError('');
  };

  const handleConfirmPay = async (e) => {
    e.preventDefault();
    const val = Number(payAmount);
    if (Number.isNaN(val) || val <= 0 || val > Number(payTarget.remaining_amount)) {
      setPayError(`Số tiền phải từ 1 đ đến ${formatCurrency(payTarget.remaining_amount)}`);
      return;
    }

    setSubmitting(true);
    try {
      await paymentApi.create({
        invoice_id: payTarget.id,
        amount: val,
        method: 'bank_transfer',
        note: 'Thu công nợ nhanh',
      });
      showToast({ title: 'Thu nợ thành công', message: `Đã ghi nhận ${formatCurrency(val)} cho ${payTarget.invoice_code}` });
      setPayTarget(null);
      loadDebts();
    } catch (err) {
      setPayError(err.message);
    } finally {
      setSubmitting(false);
    }
  };

  const handleExport = () => {
    exportRowsToCsv(
      'aquabill-cong-no.csv',
      ['Mã hóa đơn', 'Khách hàng', 'Kỳ', 'Tổng tiền', 'Đã thu', 'Còn nợ', 'Hạn TT', 'Số ngày quá hạn', 'Trạng thái'],
      table.filtered.map((r) => [
        r.invoice_code,
        r.customer_name,
        r.period,
        r.total_amount,
        r.paid_amount,
        r.remaining_amount,
        r.due_date,
        r.overdue_days,
        r.status,
      ])
    );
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
    {
      key: 'overdue_days',
      label: 'Tuổi nợ',
      render: (r) =>
        r.overdue_days > 0 ? <Badge tone="danger">Quá {r.overdue_days} ngày</Badge> : <Badge tone="success">Trong hạn</Badge>,
    },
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
        description="Theo dõi công nợ theo kỳ, phân tích tuổi nợ quá hạn và thu hồi công nợ trực tiếp."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Công nợ' }]}
        actions={
          <Button variant="outline" onClick={handleExport} disabled={table.filtered.length === 0}>
            <Download className="w-4 h-4" />
            Xuất CSV
          </Button>
        }
      />

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 mb-6">
        <StatCard title="Tổng công nợ phải thu" value={formatCurrency(totalDebt)} icon={Wallet} tone="danger" />
        <StatCard title="Hóa đơn đang nợ" value={debtRows.length} subtitle={`${overdueCount} hóa đơn quá hạn`} icon={Clock} tone="warning" />
        <StatCard title="Quá hạn 1–15 ngày" value={formatCurrency(aging.days1to15)} icon={AlertTriangle} tone="warning" />
        <StatCard title="Quá hạn > 15 ngày" value={formatCurrency(aging.days16to30 + aging.over30)} icon={AlertTriangle} tone="danger" />
      </div>

      <DataTable
        columns={columns}
        data={table.pagedData}
        loading={loading}
        error={loadError}
        onRetry={loadDebts}
        searchValue={table.search}
        onSearchChange={table.setSearch}
        searchPlaceholder="Tìm theo mã hóa đơn hoặc khách hàng..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <>
            <Select value={periodFilter} onChange={(e) => setPeriodFilter(e.target.value)} className="w-36">
              <option value="all">Tất cả kỳ</option>
              <option value="12/2026">Kỳ 12/2026</option>
              <option value="11/2026">Kỳ 11/2026</option>
            </Select>
            <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} className="w-48">
              <option value="all">Mọi trạng thái nợ</option>
              <option value="issued">Đã phát hành</option>
              <option value="unpaid">Chưa thanh toán</option>
              <option value="partial">Thanh toán một phần</option>
              <option value="overdue">Quá hạn</option>
            </Select>
          </>
        }
      />

      <Modal
        open={Boolean(payTarget)}
        onClose={() => setPayTarget(null)}
        title={`Thu công nợ – ${payTarget?.invoice_code || ''}`}
        size="sm"
        footer={
          <>
            <Button variant="outline" onClick={() => setPayTarget(null)} disabled={submitting}>Hủy</Button>
            <Button onClick={handleConfirmPay} loading={submitting}>Xác nhận thu nợ</Button>
          </>
        }
      >
        <form onSubmit={handleConfirmPay} className="space-y-4">
          <div className="p-3 rounded-lg bg-slate-50 border border-slate-200 text-xs space-y-1">
            <p className="text-[#64748B]">Khách hàng: <strong className="text-[#0F172A]">{payTarget?.customer_name}</strong></p>
            <p className="text-[#64748B]">Số tiền còn nợ: <strong className="text-[#DC2626]">{formatCurrency(payTarget?.remaining_amount)}</strong></p>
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
