import React, { useState, useCallback, useEffect, useMemo } from 'react';
import { Plus, Pencil, Trash2, AlertTriangle } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Badge } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { readingApi, meterApi } from '../services/api';
import { formatDate, formatVolume } from '../utils/format';

export function MeterReadingsPage() {
  const { showToast } = useToast();
  const [readings, setReadings] = useState([]);
  const [meters, setMeters] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [periodFilter, setPeriodFilter] = useState('all');
  const [invoicedFilter, setInvoicedFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [confirmTarget, setConfirmTarget] = useState(null);
  const [errors, setErrors] = useState({});
  const [submitting, setSubmitting] = useState(false);

  const [form, setForm] = useState({
    period: '12/2026',
    meter_id: '',
    previous_reading: 0,
    current_reading: 0,
    reading_type: 'normal',
    meter_max_scale: 9999,
    reading_date: new Date().toISOString().slice(0, 10),
    note: '',
  });

  const loadAll = useCallback(() => {
    setLoading(true);
    setLoadError('');
    Promise.all([readingApi.list(), meterApi.list()])
      .then(([rRes, mRes]) => {
        setReadings(rRes.data || []);
        setMeters(mRes.data || []);
      })
      .catch((err) => setLoadError(err.message))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const avgConsumption = useMemo(() => {
    if (readings.length === 0) return 50;
    const sum = readings.reduce((s, r) => s + Number(r.consumption || 0), 0);
    return Math.max(10, sum / readings.length);
  }, [readings]);

  const filterFn = useCallback(
    (item, q) => {
      const matchQ =
        !q ||
        (item.meter_code || '').toLowerCase().includes(q) ||
        (item.customer_name || '').toLowerCase().includes(q);
      const matchP = periodFilter === 'all' || item.period === periodFilter;
      const matchInv =
        invoicedFilter === 'all' ||
        (invoicedFilter === 'pending' ? !item.invoiced : item.invoiced);
      return matchQ && matchP && matchInv;
    },
    [periodFilter, invoicedFilter]
  );

  const table = useDataTable(readings, { pageSize: 6, filterFn });

  const openCreate = () => {
    setEditing(null);
    const firstMeter = meters.find((m) => m.status === 'active') || meters[0];
    const base = firstMeter ? Number(firstMeter.last_reading ?? firstMeter.initial_reading ?? 0) : 0;
    setForm({
      period: '12/2026',
      meter_id: firstMeter ? firstMeter.id : '',
      previous_reading: base,
      current_reading: base + 10,
      reading_type: 'normal',
      meter_max_scale: 9999,
      reading_date: new Date().toISOString().slice(0, 10),
      note: '',
    });
    setErrors({});
    setModalOpen(true);
  };

  const openEdit = (row) => {
    setEditing(row);
    setForm({
      period: row.period,
      meter_id: row.meter_id,
      previous_reading: row.previous_reading,
      current_reading: row.current_reading,
      reading_type: row.reading_type || 'normal',
      meter_max_scale: row.meter_max_scale || 9999,
      reading_date: row.reading_date,
      note: row.note || '',
    });
    setErrors({});
    setModalOpen(true);
  };

  const handleMeterChange = (meterId) => {
    const m = meters.find((x) => x.id === Number(meterId));
    const base = m ? Number(m.last_reading ?? m.initial_reading ?? 0) : 0;
    setForm((prev) => ({
      ...prev,
      meter_id: Number(meterId),
      previous_reading: base,
      current_reading: base + 10,
    }));
  };

  const previewConsumption = useMemo(() => {
    const prev = Number(form.previous_reading || 0);
    const curr = Number(form.current_reading || 0);
    if (form.reading_type === 'rollover') {
      const scale = Number(form.meter_max_scale || 0);
      return scale > prev ? scale - prev + curr : 0;
    }
    if (form.reading_type === 'replacement' || form.reading_type === 'broken_estimate') {
      return curr >= prev ? curr - prev : curr;
    }
    return Math.max(0, curr - prev);
  }, [form]);

  const isAnomaly = previewConsumption > avgConsumption * 2.5;

  const handleSave = async (e) => {
    e.preventDefault();
    const next = {};
    const prevVal = Number(form.previous_reading);
    const currVal = Number(form.current_reading);

    if (prevVal < 0) next.previous_reading = 'Chỉ số đầu kỳ không được âm';
    if (currVal < 0) next.current_reading = 'Chỉ số cuối kỳ không được âm';
    if (form.reading_type === 'normal' && currVal < prevVal) {
      next.current_reading = 'Chỉ số cuối kỳ nhỏ hơn đầu kỳ (chọn loại Quay vòng / Thay thế nếu là ngoại lệ)';
    }
    if (form.reading_type === 'rollover' && Number(form.meter_max_scale) <= prevVal) {
      next.meter_max_scale = 'Ngưỡng tối đa đồng hồ phải > chỉ số đầu kỳ';
    }

    setErrors(next);
    if (Object.keys(next).length > 0) return;

    setSubmitting(true);
    try {
      if (editing) {
        const res = await readingApi.update(editing.id, form);
        setReadings((prev) => prev.map((r) => (r.id === editing.id ? res.data : r)));
        showToast({ title: 'Cập nhật chỉ số thành công', message: `Sản lượng: ${res.data.consumption} m³` });
      } else {
        const res = await readingApi.create(form);
        setReadings((prev) => [res.data, ...prev]);
        showToast({ title: 'Ghi chỉ số thành công', message: `Đã lưu chỉ số ${res.data.meter_code} (${res.data.consumption} m³)` });
      }
      setModalOpen(false);
    } catch (err) {
      showToast({ title: 'Không thể lưu chỉ số', message: err.message, type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleDelete = async () => {
    if (!confirmTarget) return;
    try {
      await readingApi.remove(confirmTarget.id);
      setReadings((prev) => prev.filter((r) => r.id !== confirmTarget.id));
      showToast({ title: 'Đã xóa bản ghi chỉ số', message: `Đã xóa bản ghi của ${confirmTarget.meter_code}` });
    } catch (err) {
      showToast({ title: 'Không thể xóa', message: err.message, type: 'error' });
    } finally {
      setConfirmTarget(null);
    }
  };

  const columns = [
    { key: 'period', label: 'Kỳ ghi', render: (r) => <Badge tone="secondary">{r.period}</Badge> },
    { key: 'meter_code', label: 'Mã ĐH', render: (r) => <span className="font-semibold text-[#0284C7]">{r.meter_code}</span> },
    { key: 'customer_name', label: 'Khách hàng', render: (r) => <span className="font-medium">{r.customer_name}</span> },
    { key: 'previous_reading', label: 'Đầu kỳ', align: 'right' },
    { key: 'current_reading', label: 'Cuối kỳ', align: 'right' },
    {
      key: 'consumption',
      label: 'Tiêu thụ',
      align: 'right',
      render: (r) => (
        <div className="inline-flex items-center gap-1.5">
          {Number(r.consumption) > avgConsumption * 2.5 && (
            <AlertTriangle className="w-3.5 h-3.5 text-[#D97706]" title="Tiêu thụ bất thường cao" />
          )}
          <span className="font-semibold text-[#0F172A]">{formatVolume(r.consumption)}</span>
        </div>
      ),
    },
    { key: 'reading_type', label: 'Loại ghi', render: (r) => <StatusBadge status={r.reading_type || 'normal'} /> },
    { key: 'reading_date', label: 'Ngày ghi', render: (r) => formatDate(r.reading_date) },
    {
      key: 'invoiced',
      label: 'Hóa đơn',
      render: (r) => (r.invoiced ? <Badge tone="success">Đã lập HĐ</Badge> : <Badge tone="warning">Chờ lập HĐ</Badge>),
    },
    {
      key: 'actions',
      label: 'Thao tác',
      align: 'right',
      render: (r) => (
        <div className="flex items-center justify-end gap-1">
          <Button variant="ghost" size="icon" disabled={r.invoiced} onClick={() => openEdit(r)} title="Chỉnh sửa">
            <Pencil className="w-4 h-4" />
          </Button>
          <Button variant="ghost" size="icon" disabled={r.invoiced} onClick={() => setConfirmTarget(r)} title="Xóa">
            <Trash2 className="w-4 h-4" />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Ghi nhận chỉ số nước"
        description="Ghi nhận chỉ số định kỳ, hỗ trợ đồng hồ quay vòng/thay thế và cảnh báo tiêu thụ bất thường."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Ghi chỉ số' }]}
        actions={
          <Button onClick={openCreate}>
            <Plus className="w-4 h-4" />
            Ghi chỉ số mới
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
        searchPlaceholder="Tìm theo mã đồng hồ hoặc khách hàng..."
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
            <Select value={invoicedFilter} onChange={(e) => setInvoicedFilter(e.target.value)} className="w-40">
              <option value="all">Mọi trạng thái HĐ</option>
              <option value="pending">Chờ lập hóa đơn</option>
              <option value="done">Đã lập hóa đơn</option>
            </Select>
          </>
        }
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Chỉnh sửa chỉ số nước' : 'Ghi nhận chỉ số nước mới'}
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)} disabled={submitting}>Hủy</Button>
            <Button onClick={handleSave} loading={submitting}>{editing ? 'Lưu chỉ số' : 'Ghi nhận'}</Button>
          </>
        }
      >
        <form onSubmit={handleSave} className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <FormField label="Kỳ ghi chỉ số" required>
            <Select value={form.period} onChange={(e) => setForm({ ...form, period: e.target.value })} disabled={Boolean(editing)}>
              <option value="12/2026">12/2026</option>
              <option value="11/2026">11/2026</option>
            </Select>
          </FormField>
          <FormField label="Ngày ghi nhận" required>
            <Input type="date" value={form.reading_date} onChange={(e) => setForm({ ...form, reading_date: e.target.value })} />
          </FormField>
          <div className="sm:col-span-2">
            <FormField label="Đồng hồ nước" required error={errors.meter_id}>
              <Select
                value={form.meter_id}
                onChange={(e) => handleMeterChange(e.target.value)}
                disabled={Boolean(editing)}
                error={errors.meter_id}
              >
                {meters
                  .filter((m) => m.status === 'active')
                  .map((m) => (
                    <option key={m.id} value={m.id}>
                      {m.code} – {m.customer_name} (Hiện tại: {m.last_reading ?? m.initial_reading} m³)
                    </option>
                  ))}
              </Select>
            </FormField>
          </div>

          <FormField label="Loại ghi chỉ số">
            <Select value={form.reading_type} onChange={(e) => setForm({ ...form, reading_type: e.target.value })}>
              <option value="normal">Bình thường</option>
              <option value="rollover">Đồng hồ quay vòng về 0</option>
              <option value="replacement">Thay thế đồng hồ</option>
              <option value="broken_estimate">Ước tính đồng hồ hỏng</option>
            </Select>
          </FormField>

          {form.reading_type === 'rollover' && (
            <FormField label="Ngưỡng tối đa đồng hồ" required error={errors.meter_max_scale}>
              <Input
                type="number"
                min="1"
                value={form.meter_max_scale}
                onChange={(e) => setForm({ ...form, meter_max_scale: e.target.value })}
                error={errors.meter_max_scale}
              />
            </FormField>
          )}

          <FormField label="Chỉ số đầu kỳ (m³)" required error={errors.previous_reading}>
            <Input
              type="number"
              min="0"
              value={form.previous_reading}
              onChange={(e) => setForm({ ...form, previous_reading: e.target.value })}
              error={errors.previous_reading}
            />
          </FormField>
          <FormField label="Chỉ số cuối kỳ (m³)" required error={errors.current_reading}>
            <Input
              type="number"
              min="0"
              value={form.current_reading}
              onChange={(e) => setForm({ ...form, current_reading: e.target.value })}
              error={errors.current_reading}
            />
          </FormField>

          <div className={`sm:col-span-2 p-3.5 rounded-xl border flex items-center justify-between ${isAnomaly ? 'bg-[#D97706]/10 border-[#D97706]/30' : 'bg-[#0284C7]/5 border-[#0284C7]/20'}`}>
            <div>
              <span className="text-xs font-medium text-[#0F172A] block">Lượng nước tiêu thụ dự kiến:</span>
              {isAnomaly && (
                <span className="text-[11px] text-[#D97706] font-medium flex items-center gap-1 mt-0.5">
                  <AlertTriangle className="w-3.5 h-3.5" /> Cảnh báo: sản lượng cao bất thường so với trung bình!
                </span>
              )}
            </div>
            <span className="text-base font-bold text-[#0284C7] tabular-nums">{formatVolume(previewConsumption)}</span>
          </div>

          <div className="sm:col-span-2">
            <FormField label="Ghi chú">
              <Input value={form.note} onChange={(e) => setForm({ ...form, note: e.target.value })} />
            </FormField>
          </div>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(confirmTarget)}
        onClose={() => setConfirmTarget(null)}
        onConfirm={handleDelete}
        title="Xóa bản ghi chỉ số"
        message={`Xác nhận xóa bản ghi chỉ số kỳ ${confirmTarget?.period} của đồng hồ ${confirmTarget?.meter_code}?`}
        confirmText="Xóa bản ghi"
      />
    </div>
  );
}
