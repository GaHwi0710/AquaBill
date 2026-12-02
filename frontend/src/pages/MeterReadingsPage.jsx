import React, { useState, useCallback, useEffect } from 'react';
import { Plus, Pencil, Trash2 } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { Badge } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { INITIAL_READINGS, INITIAL_METERS } from '../data/mockData';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { readingApi, meterApi } from '../services/api';
import { formatDate, formatVolume } from '../utils/format';

export function MeterReadingsPage() {
  const { showToast } = useToast();
  const [readings, setReadings] = useState(INITIAL_READINGS);
  const [meters, setMeters] = useState(INITIAL_METERS);
  const [loading, setLoading] = useState(false);
  const [periodFilter, setPeriodFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [confirmTarget, setConfirmTarget] = useState(null);
  const [errors, setErrors] = useState({});

  const [form, setForm] = useState({
    period: '12/2026',
    meter_id: INITIAL_METERS[0].id,
    previous_reading: INITIAL_METERS[0].last_reading,
    current_reading: INITIAL_METERS[0].last_reading + 15,
    reading_date: new Date().toISOString().slice(0, 10),
    staff_name: 'Đinh Tiến Đạt',
    note: '',
  });

  useEffect(() => {
    let active = true;
    setLoading(true);
    Promise.all([readingApi.list().catch(() => null), meterApi.list().catch(() => null)])
      .then(([rRes, mRes]) => {
        if (!active) return;
        if (Array.isArray(rRes?.data)) setReadings(rRes.data);
        if (Array.isArray(mRes?.data)) setMeters(mRes.data);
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
        item.meter_code.toLowerCase().includes(q) ||
        item.customer_name.toLowerCase().includes(q);
      const matchP = periodFilter === 'all' || item.period === periodFilter;
      return matchQ && matchP;
    },
    [periodFilter]
  );

  const table = useDataTable(readings, { pageSize: 6, filterFn });

  const openCreate = () => {
    setEditing(null);
    const firstMeter = meters.find((m) => m.status === 'active') || meters[0];
    setForm({
      period: '12/2026',
      meter_id: firstMeter.id,
      previous_reading: firstMeter.last_reading ?? firstMeter.initial_reading ?? 0,
      current_reading: (firstMeter.last_reading ?? firstMeter.initial_reading ?? 0) + 10,
      reading_date: new Date().toISOString().slice(0, 10),
      staff_name: 'Đinh Tiến Đạt',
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
      reading_date: row.reading_date,
      staff_name: row.staff_name,
      note: row.note || '',
    });
    setErrors({});
    setModalOpen(true);
  };

  const handleMeterChange = (meterId) => {
    const m = meters.find((x) => x.id === Number(meterId));
    const base = m ? m.last_reading ?? m.initial_reading ?? 0 : 0;
    setForm((prev) => ({
      ...prev,
      meter_id: Number(meterId),
      previous_reading: base,
      current_reading: base + 10,
    }));
  };

  const handleSave = async (e) => {
    e.preventDefault();
    const next = {};
    const prevVal = Number(form.previous_reading);
    const currVal = Number(form.current_reading);

    if (prevVal < 0) next.previous_reading = 'Chỉ số đầu kỳ không được âm';
    if (currVal < 0) next.current_reading = 'Chỉ số cuối kỳ không được âm';
    if (currVal < prevVal) next.current_reading = 'Chỉ số cuối kỳ phải lớn hơn hoặc bằng chỉ số đầu kỳ';

    if (!editing) {
      const dup = readings.find((r) => r.meter_id === Number(form.meter_id) && r.period === form.period);
      if (dup) {
        next.meter_id = `Đồng hồ này đã được ghi chỉ số trong kỳ ${form.period}`;
      }
    }

    setErrors(next);
    if (Object.keys(next).length > 0) return;

    const meter = meters.find((m) => m.id === Number(form.meter_id));
    const consumption = currVal - prevVal;

    if (editing) {
      let updated = { ...editing, ...form, previous_reading: prevVal, current_reading: currVal, consumption };
      try {
        const res = await readingApi.update(editing.id, {
          previous_reading: prevVal,
          current_reading: currVal,
          reading_date: form.reading_date,
          staff_name: form.staff_name,
          note: form.note,
        });
        if (res?.data) updated = res.data;
      } catch {
        // fallback
      }
      setReadings((prev) => prev.map((r) => (r.id === editing.id ? updated : r)));
      showToast({ title: 'Cập nhật chỉ số thành công', message: `Sản lượng tiêu thụ: ${consumption} m³` });
    } else {
      let created = {
        id: Date.now(),
        ...form,
        meter_id: Number(form.meter_id),
        meter_code: meter?.code || '',
        customer_id: meter?.customer_id || 1,
        customer_name: meter?.customer_name || '',
        customer_type_id: 1,
        previous_reading: prevVal,
        current_reading: currVal,
        consumption,
        invoiced: false,
      };
      try {
        const res = await readingApi.create(form);
        if (res?.data) created = res.data;
      } catch (err) {
        if (err.message?.includes('đã được ghi')) {
          setErrors({ meter_id: err.message });
          return;
        }
      }
      setReadings((prev) => [created, ...prev]);
      showToast({ title: 'Ghi chỉ số thành công', message: `Đã lưu chỉ số ${meter?.code} (${consumption} m³)` });
    }
    setModalOpen(false);
  };

  const handleDelete = async () => {
    if (!confirmTarget) return;
    try {
      await readingApi.remove(confirmTarget.id);
    } catch {
      // fallback
    }
    setReadings((prev) => prev.filter((r) => r.id !== confirmTarget.id));
    showToast({ title: 'Đã xóa bản ghi chỉ số', message: `Đã xóa bản ghi của ${confirmTarget.meter_code}` });
    setConfirmTarget(null);
  };

  const previewConsumption = Math.max(0, Number(form.current_reading || 0) - Number(form.previous_reading || 0));

  const columns = [
    { key: 'period', label: 'Kỳ ghi', render: (r) => <Badge tone="secondary">{r.period}</Badge> },
    { key: 'meter_code', label: 'Mã đồng hồ', render: (r) => <span className="font-semibold text-[#0284C7]">{r.meter_code}</span> },
    { key: 'customer_name', label: 'Khách hàng', render: (r) => <span className="font-medium">{r.customer_name}</span> },
    { key: 'previous_reading', label: 'Chỉ số đầu', align: 'right' },
    { key: 'current_reading', label: 'Chỉ số cuối', align: 'right' },
    {
      key: 'consumption',
      label: 'Tiêu thụ',
      align: 'right',
      render: (r) => <span className="font-semibold text-[#172B3A]">{formatVolume(r.consumption)}</span>,
    },
    { key: 'reading_date', label: 'Ngày ghi', render: (r) => formatDate(r.reading_date) },
    {
      key: 'invoiced',
      label: 'Hóa đơn',
      render: (r) =>
        r.invoiced ? <Badge tone="success">Đã lập HĐ</Badge> : <Badge tone="warning">Chưa lập HĐ</Badge>,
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
        description="Ghi nhận chỉ số đồng hồ theo từng kỳ, tự động tính lượng nước tiêu thụ và kiểm tra hợp lệ."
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
        searchValue={table.search}
        onSearchChange={table.setSearch}
        searchPlaceholder="Tìm theo mã đồng hồ hoặc khách hàng..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <Select value={periodFilter} onChange={(e) => setPeriodFilter(e.target.value)} className="w-36">
            <option value="all">Tất cả kỳ</option>
            <option value="12/2026">Kỳ 12/2026</option>
            <option value="11/2026">Kỳ 11/2026</option>
          </Select>
        }
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Chỉnh sửa chỉ số nước' : 'Ghi nhận chỉ số nước mới'}
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              Hủy
            </Button>
            <Button onClick={handleSave}>{editing ? 'Lưu chỉ số' : 'Ghi nhận'}</Button>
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
                      {m.code} – {m.customer_name}
                    </option>
                  ))}
              </Select>
            </FormField>
          </div>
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
          <div className="sm:col-span-2 p-3.5 rounded-lg bg-[#0284C7]/5 border border-[#0284C7]/20 flex items-center justify-between">
            <span className="text-xs font-medium text-[#172B3A]">Lượng nước tiêu thụ dự kiến (Q = CS_cuối - CS_đầu):</span>
            <span className="text-base font-bold text-[#0284C7]">{formatVolume(previewConsumption)}</span>
          </div>
          <FormField label="Nhân viên ghi">
            <Input value={form.staff_name} onChange={(e) => setForm({ ...form, staff_name: e.target.value })} />
          </FormField>
          <FormField label="Ghi chú">
            <Input value={form.note} onChange={(e) => setForm({ ...form, note: e.target.value })} />
          </FormField>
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
