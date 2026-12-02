import React, { useState, useCallback, useMemo, useEffect } from 'react';
import { Plus } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { INITIAL_PAYMENTS, INITIAL_INVOICES } from '../data/mockData';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { paymentApi, invoiceApi } from '../services/api';
import { formatCurrency } from '../utils/format';

export function PaymentsPage() {
  const { showToast } = useToast();
  const [payments, setPayments] = useState(INITIAL_PAYMENTS);
  const [invoices, setInvoices] = useState(INITIAL_INVOICES);
  const [loading, setLoading] = useState(false);
  const [methodFilter, setMethodFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [errors, setErrors] = useState({});

  useEffect(() => {
    let active = true;
    setLoading(true);
    Promise.all([paymentApi.list().catch(() => null), invoiceApi.list().catch(() => null)])
      .then(([pRes, iRes]) => {
        if (!active) return;
        if (Array.isArray(pRes?.data)) setPayments(pRes.data);
        if (Array.isArray(iRes?.data)) setInvoices(iRes.data);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  const payableInvoices = useMemo(
    () => invoices.filter((i) => ['unpaid', 'partial', 'overdue'].includes(i.status)),
    [invoices]
  );

  const [form, setForm] = useState({
    invoice_id: '',
    amount: 0,
    method: 'bank_transfer',
    note: '',
  });

  const filterFn = useCallback(
    (item, q) => {
      const matchQ =
        !q ||
        item.transaction_code.toLowerCase().includes(q) ||
        item.invoice_code.toLowerCase().includes(q) ||
        item.customer_name.toLowerCase().includes(q);
      const matchM = methodFilter === 'all' || item.method === methodFilter;
      return matchQ && matchM;
    },
    [methodFilter]
  );

  const table = useDataTable(payments, { pageSize: 6, filterFn });

  const openCreate = () => {
    const first = payableInvoices[0];
    setForm({
      invoice_id: first ? first.id : '',
      amount: first ? first.remaining_amount : 0,
      method: 'bank_transfer',
      note: '',
    });
    setErrors({});
    setModalOpen(true);
  };

  const handleInvoiceSelect = (invId) => {
    const inv = payableInvoices.find((i) => String(i.id) === String(invId));
    setForm((prev) => ({
      ...prev,
      invoice_id: Number(invId),
      amount: inv ? inv.remaining_amount : 0,
    }));
  };

  const handleSave = async (e) => {
    e.preventDefault();
    const inv = invoices.find((i) => String(i.id) === String(form.invoice_id));
    const payAmount = Number(form.amount);
    const next = {};

    if (!inv) next.invoice_id = 'Vui lòng chọn hóa đơn';
    if (Number.isNaN(payAmount) || payAmount <= 0) next.amount = 'Số tiền thanh toán phải > 0';
    if (inv && payAmount > inv.remaining_amount) {
      next.amount = `Số tiền vượt quá công nợ còn lại (${formatCurrency(inv.remaining_amount)})`;
    }

    setErrors(next);
    if (Object.keys(next).length > 0) return;

    const txCode = `GD-202612-${String(payments.length + 1).padStart(3, '0')}`;
    let newPayment = {
      id: Date.now(),
      transaction_code: txCode,
      invoice_id: inv.id,
      invoice_code: inv.invoice_code,
      customer_name: inv.customer_name,
      amount: payAmount,
      method: form.method,
      paid_at: new Date().toISOString().slice(0, 16).replace('T', ' '),
      collector: 'Kiều Gia Huy',
      note: form.note,
    };

    try {
      const res = await paymentApi.create({
        invoice_id: inv.id,
        amount: payAmount,
        method: form.method,
        note: form.note,
      });
      if (res?.data?.payment) newPayment = res.data.payment;
    } catch {
      // fallback
    }

    setPayments((prev) => [newPayment, ...prev]);
    setInvoices((prev) =>
      prev.map((i) => {
        if (i.id !== inv.id) return i;
        const paid = Number(i.paid_amount) + payAmount;
        const remaining = Math.max(0, Number(i.total_amount) - paid);
        return {
          ...i,
          paid_amount: paid,
          remaining_amount: remaining,
          status: remaining === 0 ? 'paid' : 'partial',
        };
      })
    );

    showToast({ title: 'Ghi nhận thanh toán thành công', message: `${newPayment.transaction_code}: ${formatCurrency(payAmount)}` });
    setModalOpen(false);
  };

  const columns = [
    { key: 'transaction_code', label: 'Mã giao dịch', render: (r) => <span className="font-semibold text-[#0284C7]">{r.transaction_code}</span> },
    { key: 'invoice_code', label: 'Mã hóa đơn', render: (r) => <span className="font-medium">{r.invoice_code}</span> },
    { key: 'customer_name', label: 'Khách hàng' },
    { key: 'amount', label: 'Số tiền thu', align: 'right', render: (r) => <span className="font-semibold text-[#16A34A]">{formatCurrency(r.amount)}</span> },
    { key: 'method', label: 'Phương thức', render: (r) => <StatusBadge status={r.method} /> },
    { key: 'paid_at', label: 'Thời gian' },
    { key: 'collector', label: 'Người thu' },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý thanh toán"
        description="Ghi nhận giao dịch thu tiền nước (thanh toán đủ hoặc một phần) và tra cứu lịch sử thu ngân."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Thanh toán' }]}
        actions={
          <Button onClick={openCreate} disabled={payableInvoices.length === 0}>
            <Plus className="w-4 h-4" />
            Ghi nhận thanh toán
          </Button>
        }
      />

      <DataTable
        columns={columns}
        data={table.pagedData}
        loading={loading}
        searchValue={table.search}
        onSearchChange={table.setSearch}
        searchPlaceholder="Tìm theo mã giao dịch, hóa đơn, khách hàng..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <Select value={methodFilter} onChange={(e) => setMethodFilter(e.target.value)} className="w-44">
            <option value="all">Tất cả phương thức</option>
            <option value="bank_transfer">Chuyển khoản</option>
            <option value="cash">Tiền mặt</option>
          </Select>
        }
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title="Ghi nhận thanh toán hóa đơn"
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              Hủy
            </Button>
            <Button onClick={handleSave}>Xác nhận thu tiền</Button>
          </>
        }
      >
        <form onSubmit={handleSave} className="space-y-4">
          <FormField label="Chọn hóa đơn cần thanh toán" required error={errors.invoice_id}>
            <Select value={form.invoice_id} onChange={(e) => handleInvoiceSelect(e.target.value)} error={errors.invoice_id}>
              {payableInvoices.map((i) => (
                <option key={i.id} value={i.id}>
                  {i.invoice_code} – {i.customer_name} (Còn nợ: {formatCurrency(i.remaining_amount)})
                </option>
              ))}
            </Select>
          </FormField>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <FormField label="Số tiền thanh toán (VNĐ)" required error={errors.amount}>
              <Input
                type="number"
                min="1"
                value={form.amount}
                onChange={(e) => setForm({ ...form, amount: e.target.value })}
                error={errors.amount}
              />
            </FormField>
            <FormField label="Phương thức thanh toán" required>
              <Select value={form.method} onChange={(e) => setForm({ ...form, method: e.target.value })}>
                <option value="bank_transfer">Chuyển khoản ngân hàng</option>
                <option value="cash">Tiền mặt tại quầy</option>
              </Select>
            </FormField>
          </div>
          <FormField label="Ghi chú giao dịch">
            <Input value={form.note} onChange={(e) => setForm({ ...form, note: e.target.value })} placeholder="VD: Số tham chiếu ngân hàng..." />
          </FormField>
        </form>
      </Modal>
    </div>
  );
}
