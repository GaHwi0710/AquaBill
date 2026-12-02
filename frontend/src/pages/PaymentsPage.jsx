import React, { useState, useCallback, useMemo, useEffect } from 'react';
import { Plus, Receipt, Printer } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { paymentApi, invoiceApi } from '../services/api';
import { formatCurrency } from '../utils/format';

export function PaymentsPage() {
  const { showToast } = useToast();
  const [payments, setPayments] = useState([]);
  const [invoices, setInvoices] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [methodFilter, setMethodFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [receipt, setReceipt] = useState(null);
  const [errors, setErrors] = useState({});
  const [submitting, setSubmitting] = useState(false);

  const loadAll = useCallback(() => {
    setLoading(true);
    setLoadError('');
    Promise.all([paymentApi.list(), invoiceApi.list()])
      .then(([pRes, iRes]) => {
        setPayments(pRes.data || []);
        setInvoices(iRes.data || []);
      })
      .catch((err) => setLoadError(err.message))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const payableInvoices = useMemo(
    () => invoices.filter((i) => ['issued', 'unpaid', 'partial', 'overdue'].includes(i.status) && Number(i.remaining_amount) > 0),
    [invoices]
  );

  const [form, setForm] = useState({ invoice_id: '', amount: 0, method: 'bank_transfer', note: '' });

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
    if (inv && payAmount > Number(inv.remaining_amount)) {
      next.amount = `Số tiền vượt quá công nợ còn lại (${formatCurrency(inv.remaining_amount)})`;
    }

    setErrors(next);
    if (Object.keys(next).length > 0) return;

    setSubmitting(true);
    try {
      const res = await paymentApi.create({
        invoice_id: inv.id,
        amount: payAmount,
        method: form.method,
        note: form.note,
      });
      showToast({
        title: 'Ghi nhận thanh toán thành công',
        message: `${res.data.payment.transaction_code}: ${formatCurrency(payAmount)}`,
      });
      setModalOpen(false);
      setReceipt(res.data.payment);
      loadAll();
    } catch (err) {
      showToast({ title: 'Không thể ghi nhận thanh toán', message: err.message, type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const columns = [
    { key: 'transaction_code', label: 'Mã giao dịch', render: (r) => <span className="font-semibold text-[#0284C7]">{r.transaction_code}</span> },
    { key: 'invoice_code', label: 'Mã hóa đơn', render: (r) => <span className="font-medium">{r.invoice_code}</span> },
    { key: 'customer_name', label: 'Khách hàng' },
    { key: 'amount', label: 'Số tiền thu', align: 'right', render: (r) => <span className="font-semibold text-[#16A34A]">{formatCurrency(r.amount)}</span> },
    { key: 'method', label: 'Phương thức', render: (r) => <StatusBadge status={r.method} /> },
    { key: 'paid_at', label: 'Thời gian' },
    { key: 'collector', label: 'Người thu' },
    {
      key: 'actions',
      label: 'Biên nhận',
      align: 'right',
      render: (r) => (
        <Button variant="ghost" size="icon" onClick={() => setReceipt(r)} title="Xem biên nhận">
          <Receipt className="w-4 h-4" />
        </Button>
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý thanh toán"
        description="Ghi nhận thanh toán đủ hoặc một phần, ngăn thu trùng/vượt nợ và xuất biên nhận."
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
        error={loadError}
        onRetry={loadAll}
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
            <Button variant="outline" onClick={() => setModalOpen(false)} disabled={submitting}>Hủy</Button>
            <Button onClick={handleSave} loading={submitting}>Xác nhận thu tiền</Button>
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
              <Input type="number" min="1" value={form.amount} onChange={(e) => setForm({ ...form, amount: e.target.value })} error={errors.amount} />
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

      {/* Receipt Modal */}
      <Modal
        open={Boolean(receipt)}
        onClose={() => setReceipt(null)}
        title={`Biên nhận thanh toán – ${receipt?.transaction_code || ''}`}
        size="sm"
        footer={
          <>
            <Button variant="outline" onClick={() => window.print()}>
              <Printer className="w-4 h-4" />
              In biên nhận
            </Button>
            <Button onClick={() => setReceipt(null)}>Đóng</Button>
          </>
        }
      >
        {receipt && (
          <div className="space-y-3 text-xs bg-slate-50 p-4 rounded-xl border border-slate-200">
            <div className="flex justify-between"><span className="text-[#64748B]">Mã giao dịch:</span><strong>{receipt.transaction_code}</strong></div>
            <div className="flex justify-between"><span className="text-[#64748B]">Hóa đơn:</span><strong>{receipt.invoice_code}</strong></div>
            <div className="flex justify-between"><span className="text-[#64748B]">Khách hàng:</span><strong>{receipt.customer_name}</strong></div>
            <div className="flex justify-between"><span className="text-[#64748B]">Số tiền thu:</span><strong className="text-[#16A34A] text-sm">{formatCurrency(receipt.amount)}</strong></div>
            <div className="flex justify-between"><span className="text-[#64748B]">Phương thức:</span><StatusBadge status={receipt.method} /></div>
            <div className="flex justify-between"><span className="text-[#64748B]">Thời gian:</span><span>{receipt.paid_at}</span></div>
            <div className="flex justify-between"><span className="text-[#64748B]">Người thu:</span><span>{receipt.collector}</span></div>
          </div>
        )}
      </Modal>
    </div>
  );
}
