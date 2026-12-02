import React, { useState, useCallback, useMemo, useEffect } from 'react';
import { Plus, Eye, Ban, Printer, Send } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { ActionMenu } from '../components/ui/ActionMenu';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { invoiceApi, readingApi } from '../services/api';
import { formatCurrency, formatVolume, formatDate } from '../utils/format';

export function InvoicesPage() {
  const { showToast } = useToast();
  const [invoices, setInvoices] = useState([]);
  const [readings, setReadings] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [periodFilter, setPeriodFilter] = useState('all');
  const [detailTarget, setDetailTarget] = useState(null);
  const [createOpen, setCreateOpen] = useState(false);
  const [cancelTarget, setCancelTarget] = useState(null);

  const uninvoicedReadings = useMemo(() => readings.filter((r) => !r.invoiced), [readings]);
  const [selectedReadingId, setSelectedReadingId] = useState('');
  const [dueDate, setDueDate] = useState('2026-12-20');
  const [initialStatus, setInitialStatus] = useState('issued');
  const [note, setNote] = useState('');
  const [previewData, setPreviewData] = useState(null);
  const [previewLoading, setPreviewLoading] = useState(false);
  const [previewError, setPreviewError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const periodOptions = useMemo(() => {
    const set = new Set(['12/2026', '11/2026']);
    invoices.forEach((i) => i.period && set.add(i.period));
    readings.forEach((r) => r.period && set.add(r.period));
    return Array.from(set).sort().reverse();
  }, [invoices, readings]);

  const loadAll = useCallback(() => {
    setLoading(true);
    setLoadError('');
    Promise.all([invoiceApi.list(), readingApi.list()])
      .then(([invRes, readRes]) => {
        setInvoices(invRes.data || []);
        setReadings(readRes.data || []);
      })
      .catch((err) => setLoadError(err.message))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  // Always fetch official calculation preview from Backend (single source of truth)
  useEffect(() => {
    if (!createOpen || !selectedReadingId) {
      setPreviewData(null);
      setPreviewLoading(false);
      return undefined;
    }
    let active = true;
    setPreviewLoading(true);
    setPreviewError('');
    invoiceApi
      .preview({ meter_reading_id: Number(selectedReadingId) })
      .then((res) => {
        if (active) setPreviewData(res.data);
      })
      .catch((err) => {
        if (active) {
          setPreviewData(null);
          setPreviewError(err.message);
        }
      })
      .finally(() => {
        if (active) setPreviewLoading(false);
      });
    return () => {
      active = false;
    };
  }, [createOpen, selectedReadingId]);

  const filterFn = useCallback(
    (item, q) => {
      const matchQ =
        !q ||
        item.invoice_code.toLowerCase().includes(q) ||
        (item.customer_name || '').toLowerCase().includes(q);
      const matchS = statusFilter === 'all' || item.status === statusFilter;
      const matchP = periodFilter === 'all' || item.period === periodFilter;
      return matchQ && matchS && matchP;
    },
    [statusFilter, periodFilter]
  );

  const table = useDataTable(invoices, { pageSize: 6, filterFn });

  const openCreate = () => {
    setSelectedReadingId(uninvoicedReadings[0]?.id ? String(uninvoicedReadings[0].id) : '');
    setNote('');
    setInitialStatus('issued');
    setPreviewError('');
    setCreateOpen(true);
  };

  const openDetail = async (row) => {
    try {
      const res = await invoiceApi.getById(row.id);
      setDetailTarget(res.data);
    } catch {
      setDetailTarget(row);
    }
  };

  const handleCreateInvoice = async (e) => {
    e.preventDefault();
    if (!selectedReadingId) return;
    setSubmitting(true);
    try {
      const res = await invoiceApi.create({
        meter_reading_id: Number(selectedReadingId),
        due_date: dueDate,
        status: initialStatus,
        note,
      });
      showToast({
        title: 'Lập hóa đơn thành công',
        message: `Đã xuất hóa đơn ${res.data.invoice_code}`,
      });
      setCreateOpen(false);
      loadAll();
    } catch (err) {
      showToast({ title: 'Không thể lập hóa đơn', message: err.message, type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleIssueDraft = async (row) => {
    try {
      await invoiceApi.update(row.id, { status: 'issued' });
      showToast({ title: 'Đã phát hành hóa đơn', message: row.invoice_code });
      loadAll();
    } catch (err) {
      showToast({ title: 'Không thể phát hành', message: err.message, type: 'error' });
    }
  };

  const handleCancelInvoice = async () => {
    if (!cancelTarget || submitting) return;
    setSubmitting(true);
    try {
      await invoiceApi.update(cancelTarget.id, { status: 'cancelled' });
      showToast({ title: 'Đã hủy hóa đơn', message: `Hóa đơn ${cancelTarget.invoice_code} đã chuyển sang Đã hủy` });
      loadAll();
    } catch (err) {
      showToast({ title: 'Không thể hủy hóa đơn', message: err.message, type: 'error' });
    } finally {
      setSubmitting(false);
      setCancelTarget(null);
    }
  };

  const columns = [
    { key: 'invoice_code', label: 'Mã hóa đơn', render: (r) => <span className="font-semibold text-[#0284C7]">{r.invoice_code}</span> },
    { key: 'customer_name', label: 'Khách hàng', render: (r) => <span className="font-medium">{r.customer_name}</span> },
    { key: 'period', label: 'Kỳ' },
    { key: 'consumption', label: 'Tiêu thụ', align: 'right', render: (r) => formatVolume(r.consumption) },
    { key: 'total_amount', label: 'Tổng tiền', align: 'right', render: (r) => <span className="font-semibold">{formatCurrency(r.total_amount)}</span> },
    { key: 'due_date', label: 'Hạn TT', render: (r) => formatDate(r.due_date) },
    { key: 'status', label: 'Trạng thái', render: (r) => <StatusBadge status={r.status} /> },
    {
      key: 'actions',
      label: 'Thao tác',
      align: 'right',
      render: (r) => (
        <ActionMenu
          items={[
            { label: 'Xem chi tiết & In', icon: Eye, onClick: () => openDetail(r) },
            { label: 'Phát hành hóa đơn', icon: Send, hidden: r.status !== 'draft', onClick: () => handleIssueDraft(r) },
            {
              label: 'Hủy hóa đơn',
              icon: Ban,
              danger: true,
              disabled: Number(r.paid_amount) > 0 || r.status === 'cancelled',
              onClick: () => setCancelTarget(r),
            },
          ]}
        />
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý hóa đơn"
        description="Lập hóa đơn từ chỉ số chờ xử lý, xem trước từ Backend Engine, in hóa đơn và quản lý trạng thái."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Hóa đơn' }]}
        actions={
          <Button onClick={openCreate} disabled={uninvoicedReadings.length === 0}>
            <Plus className="w-4 h-4" />
            Lập hóa đơn ({uninvoicedReadings.length} chờ)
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
        searchPlaceholder="Tìm theo mã hóa đơn hoặc khách hàng..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <>
            <Select value={periodFilter} onChange={(e) => setPeriodFilter(e.target.value)} className="w-36">
              <option value="all">Tất cả kỳ</option>
              {periodOptions.map((p) => (
                <option key={p} value={p}>Kỳ {p}</option>
              ))}
            </Select>
            <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} className="w-48">
              <option value="all">Tất cả trạng thái</option>
              <option value="draft">Bản nháp</option>
              <option value="issued">Đã phát hành</option>
              <option value="unpaid">Chưa thanh toán</option>
              <option value="partial">Thanh toán một phần</option>
              <option value="paid">Đã thanh toán</option>
              <option value="overdue">Quá hạn</option>
              <option value="cancelled">Đã hủy</option>
            </Select>
          </>
        }
      />

      {/* Invoice Detail & Print Modal */}
      <Modal
        open={Boolean(detailTarget)}
        onClose={() => setDetailTarget(null)}
        title={`Hóa đơn tiền nước – ${detailTarget?.invoice_code || ''}`}
        subtitle={`Khách hàng: ${detailTarget?.customer_name || ''} • Kỳ ${detailTarget?.period || ''}`}
        size="lg"
        footer={
          <>
            <Button variant="outline" onClick={() => window.print()}>
              <Printer className="w-4 h-4" />
              In hóa đơn
            </Button>
            <Button onClick={() => setDetailTarget(null)}>Đóng</Button>
          </>
        }
      >
        {detailTarget && (
          <div className="space-y-4">
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 p-3.5 bg-slate-50 rounded-xl border border-slate-200/70 text-xs">
              <div><p className="text-[#64748B]">Chỉ số đầu kỳ</p><p className="font-semibold mt-0.5">{detailTarget.previous_reading} m³</p></div>
              <div><p className="text-[#64748B]">Chỉ số cuối kỳ</p><p className="font-semibold mt-0.5">{detailTarget.current_reading} m³</p></div>
              <div><p className="text-[#64748B]">Lượng tiêu thụ</p><p className="font-semibold text-[#0284C7] mt-0.5">{formatVolume(detailTarget.consumption)}</p></div>
              <div><p className="text-[#64748B]">Trạng thái</p><div className="mt-0.5"><StatusBadge status={detailTarget.status} /></div></div>
            </div>

            <div className="border border-slate-200 rounded-xl overflow-hidden">
              <table className="w-full text-xs text-left">
                <thead className="bg-slate-50 border-b border-slate-200 text-[#64748B]">
                  <tr>
                    <th className="px-3.5 py-2.5 font-semibold">Bậc</th>
                    <th className="px-3.5 py-2.5 font-semibold">Mức tiêu thụ</th>
                    <th className="px-3.5 py-2.5 font-semibold text-right">Sản lượng</th>
                    <th className="px-3.5 py-2.5 font-semibold text-right">Đơn giá</th>
                    <th className="px-3.5 py-2.5 font-semibold text-right">Thành tiền</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {(detailTarget.details || []).map((d) => (
                    <tr key={d.tier_order}>
                      <td className="px-3.5 py-2.5 font-medium">Bậc {d.tier_order}</td>
                      <td className="px-3.5 py-2.5">{d.range_label}</td>
                      <td className="px-3.5 py-2.5 text-right">{d.quantity} m³</td>
                      <td className="px-3.5 py-2.5 text-right">{formatCurrency(d.unit_price)}</td>
                      <td className="px-3.5 py-2.5 text-right font-semibold">{formatCurrency(d.amount)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="space-y-1.5 text-sm border-t border-slate-100 pt-3">
              <div className="flex justify-between text-[#64748B]"><span>Tiền nước trước thuế</span><span className="font-medium text-[#0F172A]">{formatCurrency(detailTarget.water_amount)}</span></div>
              <div className="flex justify-between text-[#64748B]"><span>Thuế VAT</span><span className="font-medium text-[#0F172A]">{formatCurrency(detailTarget.tax_amount)}</span></div>
              <div className="flex justify-between text-[#64748B]"><span>Phí bảo vệ môi trường</span><span className="font-medium text-[#0F172A]">{formatCurrency(detailTarget.env_fee_amount)}</span></div>
              <div className="flex justify-between text-base font-bold text-[#0F172A] pt-2 border-t border-slate-100">
                <span>Tổng tiền thanh toán</span>
                <span className="text-[#0284C7]">{formatCurrency(detailTarget.total_amount)}</span>
              </div>
            </div>
          </div>
        )}
      </Modal>

      {/* Create Invoice Modal */}
      <Modal
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        title="Lập hóa đơn tiền nước mới"
        subtitle="Bảng tính tiền được tính trực tiếp từ Backend Billing Engine."
        size="lg"
        footer={
          <>
            <Button variant="outline" onClick={() => setCreateOpen(false)} disabled={submitting}>Hủy</Button>
            <Button onClick={handleCreateInvoice} loading={submitting} disabled={!selectedReadingId || !previewData}>
              Xác nhận lập hóa đơn
            </Button>
          </>
        }
      >
        <form onSubmit={handleCreateInvoice} className="space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div className="sm:col-span-2">
              <FormField label="Bản ghi chỉ số chờ lập hóa đơn" required>
                <Select value={selectedReadingId} onChange={(e) => setSelectedReadingId(e.target.value)}>
                  {uninvoicedReadings.map((r) => (
                    <option key={r.id} value={r.id}>
                      {r.meter_code} – {r.customer_name} ({r.consumption} m³)
                    </option>
                  ))}
                </Select>
              </FormField>
            </div>
            <FormField label="Trạng thái khởi tạo">
              <Select value={initialStatus} onChange={(e) => setInitialStatus(e.target.value)}>
                <option value="issued">Phát hành ngay</option>
                <option value="draft">Lưu bản nháp</option>
              </Select>
            </FormField>
            <FormField label="Hạn thanh toán" required>
              <Input type="date" value={dueDate} onChange={(e) => setDueDate(e.target.value)} />
            </FormField>
            <div className="sm:col-span-2">
              <FormField label="Ghi chú hóa đơn">
                <Input value={note} onChange={(e) => setNote(e.target.value)} placeholder="VD: Hóa đơn tiền nước kỳ 12/2026" />
              </FormField>
            </div>
          </div>

          {previewLoading && (
            <p className="text-xs text-[#64748B]">Đang tính tiền nước từ Backend...</p>
          )}

          {previewError && <p className="text-xs text-[#DC2626]">{previewError}</p>}

          {previewData && (
            <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-2.5">
              <div className="flex items-center justify-between text-xs font-semibold text-[#0F172A]">
                <span>Bảng tính từ Backend ({formatVolume(previewData.consumption)} • {previewData.tariff_code})</span>
                <span className="text-[#0284C7] text-sm">{formatCurrency(previewData.total_amount)}</span>
              </div>
              <div className="divide-y divide-slate-200/70 text-xs">
                {previewData.details.map((d) => (
                  <div key={d.tier_order} className="py-1.5 flex justify-between">
                    <span>Bậc {d.tier_order} ({d.range_label}): {d.quantity} m³ × {formatCurrency(d.unit_price)}</span>
                    <span className="font-semibold">{formatCurrency(d.amount)}</span>
                  </div>
                ))}
              </div>
              <div className="pt-2 border-t border-slate-200 text-xs text-[#64748B] flex justify-between">
                <span>Thuế VAT + Phí BVMT</span>
                <span>{formatCurrency(previewData.tax_amount + previewData.env_fee_amount)}</span>
              </div>
            </div>
          )}
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(cancelTarget)}
        onClose={() => !submitting && setCancelTarget(null)}
        onConfirm={handleCancelInvoice}
        loading={submitting}
        title="Hủy hóa đơn"
        message={`Xác nhận hủy hóa đơn ${cancelTarget?.invoice_code}? Thao tác này không thể hoàn tác.`}
        confirmText="Hủy hóa đơn"
      />
    </div>
  );
}
