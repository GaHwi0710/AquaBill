import React, { useState, useCallback, useMemo, useEffect } from 'react';
import { Plus, Eye, Ban } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { INITIAL_INVOICES, INITIAL_READINGS, INITIAL_TARIFFS } from '../data/mockData';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { invoiceApi, readingApi, tariffApi } from '../services/api';
import { formatCurrency, formatVolume, formatDate, calculateTieredWaterBill } from '../utils/format';

export function InvoicesPage() {
  const { showToast } = useToast();
  const [invoices, setInvoices] = useState(INITIAL_INVOICES);
  const [readings, setReadings] = useState(INITIAL_READINGS);
  const [tariffs, setTariffs] = useState(INITIAL_TARIFFS);
  const [loading, setLoading] = useState(false);
  const [statusFilter, setStatusFilter] = useState('all');
  const [detailTarget, setDetailTarget] = useState(null);
  const [createOpen, setCreateOpen] = useState(false);
  const [cancelTarget, setCancelTarget] = useState(null);

  const uninvoicedReadings = useMemo(() => readings.filter((r) => !r.invoiced), [readings]);
  const [selectedReadingId, setSelectedReadingId] = useState('');
  const [dueDate, setDueDate] = useState('2026-12-20');
  const [note, setNote] = useState('');

  useEffect(() => {
    let active = true;
    setLoading(true);
    Promise.all([
      invoiceApi.list().catch(() => null),
      readingApi.list().catch(() => null),
      tariffApi.list().catch(() => null),
    ])
      .then(([invRes, readRes, tarRes]) => {
        if (!active) return;
        if (Array.isArray(invRes?.data)) setInvoices(invRes.data);
        if (Array.isArray(readRes?.data)) setReadings(readRes.data);
        if (Array.isArray(tarRes?.data)) setTariffs(tarRes.data);
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  const filterFn = useCallback(
    (item, q) => {
      const matchQ =
        !q ||
        item.invoice_code.toLowerCase().includes(q) ||
        (item.customer_name || '').toLowerCase().includes(q);
      const matchS = statusFilter === 'all' || item.status === statusFilter;
      return matchQ && matchS;
    },
    [statusFilter]
  );

  const table = useDataTable(invoices, { pageSize: 6, filterFn });

  const openCreateModal = () => {
    setSelectedReadingId(uninvoicedReadings[0]?.id ? String(uninvoicedReadings[0].id) : '');
    setNote('');
    setCreateOpen(true);
  };

  const selectedReading = useMemo(
    () => readings.find((r) => String(r.id) === String(selectedReadingId)) || null,
    [readings, selectedReadingId]
  );

  const previewCalculation = useMemo(() => {
    if (!selectedReading) return null;
    const tariff =
      tariffs.find((t) => t.customer_type_id === selectedReading.customer_type_id && t.status === 'active') ||
      tariffs[0];
    return calculateTieredWaterBill(selectedReading.consumption, tariff);
  }, [selectedReading, tariffs]);

  const handleCreateInvoice = async (e) => {
    e.preventDefault();
    if (!selectedReading || !previewCalculation) return;

    const code = `HD-202612-${String(100 + invoices.length + 1).padStart(4, '0')}`;
    let newInvoice = {
      id: Date.now(),
      invoice_code: code,
      customer_id: selectedReading.customer_id,
      customer_name: selectedReading.customer_name,
      meter_reading_id: selectedReading.id,
      period: selectedReading.period,
      previous_reading: selectedReading.previous_reading,
      current_reading: selectedReading.current_reading,
      consumption: selectedReading.consumption,
      water_amount: previewCalculation.water_amount,
      tax_amount: previewCalculation.tax_amount,
      env_fee_amount: previewCalculation.env_fee_amount,
      total_amount: previewCalculation.total_amount,
      paid_amount: 0,
      remaining_amount: previewCalculation.total_amount,
      issue_date: new Date().toISOString().slice(0, 10),
      due_date: dueDate,
      status: 'unpaid',
      note,
      details: previewCalculation.details,
    };

    try {
      const res = await invoiceApi.create({
        meter_reading_id: selectedReading.id,
        due_date: dueDate,
        note,
      });
      if (res?.data) {
        newInvoice = { ...newInvoice, ...res.data };
      }
    } catch {
      // fallback local
    }

    setInvoices((prev) => [newInvoice, ...prev]);
    setReadings((prev) => prev.map((r) => (r.id === selectedReading.id ? { ...r, invoiced: true } : r)));
    showToast({ title: 'Lập hóa đơn thành công', message: `Đã xuất hóa đơn ${newInvoice.invoice_code} cho ${selectedReading.customer_name}` });
    setCreateOpen(false);
  };

  const handleCancelInvoice = async () => {
    if (!cancelTarget) return;
    try {
      await invoiceApi.update(cancelTarget.id, { status: 'cancelled' });
    } catch {
      // fallback
    }
    setInvoices((prev) => prev.map((i) => (i.id === cancelTarget.id ? { ...i, status: 'cancelled' } : i)));
    showToast({ title: 'Đã hủy hóa đơn', message: `Hóa đơn ${cancelTarget.invoice_code} đã chuyển sang Đã hủy` });
    setCancelTarget(null);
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
        <div className="flex items-center justify-end gap-1">
          <Button variant="ghost" size="icon" onClick={() => setDetailTarget(r)} title="Xem chi tiết">
            <Eye className="w-4 h-4" />
          </Button>
          <Button
            variant="ghost"
            size="icon"
            disabled={Number(r.paid_amount) > 0 || r.status === 'cancelled'}
            onClick={() => setCancelTarget(r)}
            title="Hủy hóa đơn"
          >
            <Ban className="w-4 h-4" />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý hóa đơn"
        description="Lập hóa đơn tiền nước theo biểu giá bậc thang, tra cứu chi tiết từng bậc và theo dõi trạng thái thanh toán."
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
        searchValue={table.search}
        onSearchChange={table.setSearch}
        searchPlaceholder="Tìm theo mã hóa đơn hoặc khách hàng..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} className="w-48">
            <option value="all">Tất cả trạng thái</option>
            <option value="unpaid">Chưa thanh toán</option>
            <option value="partial">Thanh toán một phần</option>
            <option value="paid">Đã thanh toán</option>
            <option value="overdue">Quá hạn</option>
            <option value="cancelled">Đã hủy</option>
          </Select>
        }
      />

      <Modal
        open={Boolean(detailTarget)}
        onClose={() => setDetailTarget(null)}
        title={`Chi tiết hóa đơn ${detailTarget?.invoice_code || ''}`}
        subtitle={`Khách hàng: ${detailTarget?.customer_name || ''} • Kỳ ${detailTarget?.period || ''}`}
        size="lg"
        footer={<Button onClick={() => setDetailTarget(null)}>Đóng</Button>}
      >
        {detailTarget && (
          <div className="space-y-4">
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 p-3.5 bg-slate-50 rounded-lg border border-slate-200/70 text-xs">
              <div>
                <p className="text-[#64748B]">Chỉ số đầu kỳ</p>
                <p className="font-semibold text-[#172B3A] mt-0.5">{detailTarget.previous_reading} m³</p>
              </div>
              <div>
                <p className="text-[#64748B]">Chỉ số cuối kỳ</p>
                <p className="font-semibold text-[#172B3A] mt-0.5">{detailTarget.current_reading} m³</p>
              </div>
              <div>
                <p className="text-[#64748B]">Lượng tiêu thụ</p>
                <p className="font-semibold text-[#0284C7] mt-0.5">{formatVolume(detailTarget.consumption)}</p>
              </div>
              <div>
                <p className="text-[#64748B]">Trạng thái</p>
                <div className="mt-0.5">
                  <StatusBadge status={detailTarget.status} />
                </div>
              </div>
            </div>

            <div className="border border-slate-200 rounded-lg overflow-hidden">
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
              <div className="flex justify-between text-[#64748B]">
                <span>Tiền nước trước thuế</span>
                <span className="font-medium text-[#172B3A]">{formatCurrency(detailTarget.water_amount)}</span>
              </div>
              <div className="flex justify-between text-[#64748B]">
                <span>Thuế VAT (5%)</span>
                <span className="font-medium text-[#172B3A]">{formatCurrency(detailTarget.tax_amount)}</span>
              </div>
              <div className="flex justify-between text-[#64748B]">
                <span>Phí bảo vệ môi trường (10%)</span>
                <span className="font-medium text-[#172B3A]">{formatCurrency(detailTarget.env_fee_amount)}</span>
              </div>
              <div className="flex justify-between text-base font-bold text-[#172B3A] pt-2 border-t border-slate-100">
                <span>Tổng tiền thanh toán</span>
                <span className="text-[#0284C7]">{formatCurrency(detailTarget.total_amount)}</span>
              </div>
            </div>
          </div>
        )}
      </Modal>

      <Modal
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        title="Lập hóa đơn tiền nước mới"
        subtitle="Chọn bản ghi chỉ số chưa xuất hóa đơn để hệ thống tự động tính tiền bậc thang."
        size="lg"
        footer={
          <>
            <Button variant="outline" onClick={() => setCreateOpen(false)}>
              Hủy
            </Button>
            <Button onClick={handleCreateInvoice} disabled={!selectedReading}>
              Xác nhận lập hóa đơn
            </Button>
          </>
        }
      >
        <form onSubmit={handleCreateInvoice} className="space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <FormField label="Bản ghi chỉ số chờ lập hóa đơn" required>
              <Select value={selectedReadingId} onChange={(e) => setSelectedReadingId(e.target.value)}>
                {uninvoicedReadings.map((r) => (
                  <option key={r.id} value={r.id}>
                    {r.meter_code} – {r.customer_name} ({r.consumption} m³)
                  </option>
                ))}
              </Select>
            </FormField>
            <FormField label="Hạn thanh toán" required>
              <Input type="date" value={dueDate} onChange={(e) => setDueDate(e.target.value)} />
            </FormField>
          </div>

          {previewCalculation && (
            <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-2.5">
              <div className="flex items-center justify-between text-xs font-semibold text-[#172B3A]">
                <span>Bảng tính thử tiền nước ({formatVolume(previewCalculation.consumption)})</span>
                <span className="text-[#0284C7] text-sm">{formatCurrency(previewCalculation.total_amount)}</span>
              </div>
              <div className="divide-y divide-slate-200/70 text-xs">
                {previewCalculation.details.map((d) => (
                  <div key={d.tier_order} className="py-1.5 flex justify-between">
                    <span>
                      Bậc {d.tier_order} ({d.range_label}): {d.quantity} m³ × {formatCurrency(d.unit_price)}
                    </span>
                    <span className="font-semibold">{formatCurrency(d.amount)}</span>
                  </div>
                ))}
              </div>
              <div className="pt-2 border-t border-slate-200 text-xs text-[#64748B] flex justify-between">
                <span>Thuế VAT + Phí BVMT</span>
                <span>{formatCurrency(previewCalculation.tax_amount + previewCalculation.env_fee_amount)}</span>
              </div>
            </div>
          )}

          <FormField label="Ghi chú hóa đơn">
            <Input value={note} onChange={(e) => setNote(e.target.value)} placeholder="VD: Hóa đơn tiền nước kỳ 12/2026" />
          </FormField>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(cancelTarget)}
        onClose={() => setCancelTarget(null)}
        onConfirm={handleCancelInvoice}
        title="Hủy hóa đơn"
        message={`Xác nhận hủy hóa đơn ${cancelTarget?.invoice_code}? Thao tác này không thể hoàn tác.`}
        confirmText="Hủy hóa đơn"
      />
    </div>
  );
}
