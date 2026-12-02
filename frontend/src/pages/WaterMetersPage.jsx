import React, { useState, useCallback, useEffect } from 'react';
import { Plus, Pencil, RefreshCw, Eye } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal } from '../components/ui/Modal';
import { ActionMenu } from '../components/ui/ActionMenu';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { meterApi, customerApi } from '../services/api';
import { formatDate, formatVolume } from '../utils/format';

export function WaterMetersPage() {
  const { showToast } = useToast();
  const [meters, setMeters] = useState([]);
  const [customers, setCustomers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [detail, setDetail] = useState(null);
  const [replaceTarget, setReplaceTarget] = useState(null);
  const [replaceForm, setReplaceForm] = useState({
    new_code: '',
    new_serial_number: '',
    old_meter_final_reading: 0,
    new_meter_initial_reading: 0,
    reason: 'Thay thế đồng hồ hỏng / hết hạn kiểm định',
  });
  const [errors, setErrors] = useState({});
  const [submitting, setSubmitting] = useState(false);
  const [form, setForm] = useState({
    code: '',
    serial_number: '',
    customer_id: '',
    installed_at: new Date().toISOString().slice(0, 10),
    initial_reading: 0,
    status: 'active',
    note: '',
  });

  const loadAll = useCallback(() => {
    setLoading(true);
    setLoadError('');
    Promise.all([meterApi.list(), customerApi.list()])
      .then(([mRes, cRes]) => {
        setMeters(mRes.data || []);
        setCustomers(cRes.data || []);
      })
      .catch((err) => setLoadError(err.message))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const filterFn = useCallback(
    (item, q) => {
      const matchQ =
        !q ||
        item.code.toLowerCase().includes(q) ||
        item.serial_number.toLowerCase().includes(q) ||
        (item.customer_name || '').toLowerCase().includes(q);
      const matchS = statusFilter === 'all' || item.status === statusFilter;
      return matchQ && matchS;
    },
    [statusFilter]
  );

  const table = useDataTable(meters, { pageSize: 6, filterFn });

  const openCreate = () => {
    setEditing(null);
    setForm({
      code: `DH-${1001 + meters.length}`,
      serial_number: `SN-VN-2026-00${meters.length + 1}`,
      customer_id: customers[0]?.id || '',
      installed_at: new Date().toISOString().slice(0, 10),
      initial_reading: 0,
      status: 'active',
      note: '',
    });
    setErrors({});
    setModalOpen(true);
  };

  const openEdit = (row) => {
    setEditing(row);
    setForm({
      code: row.code,
      serial_number: row.serial_number,
      customer_id: row.customer_id,
      installed_at: row.installed_at,
      initial_reading: row.initial_reading,
      status: row.status,
      note: row.note || '',
    });
    setErrors({});
    setModalOpen(true);
  };

  const openDetail = async (row) => {
    try {
      const res = await meterApi.getById(row.id);
      setDetail(res.data);
    } catch (err) {
      showToast({ title: 'Lỗi tải chi tiết', message: err.message, type: 'error' });
    }
  };

  const openReplace = (row) => {
    setReplaceTarget(row);
    setReplaceForm({
      new_code: `DH-${1001 + meters.length}`,
      new_serial_number: `SN-VN-2026-R${meters.length + 1}`,
      old_meter_final_reading: row.last_reading ?? row.initial_reading ?? 0,
      new_meter_initial_reading: 0,
      reason: 'Thay mới đồng hồ định kỳ / hỏng hóc',
    });
  };

  const handleSave = async (e) => {
    e.preventDefault();
    const next = {};
    if (!form.code.trim()) next.code = 'Mã đồng hồ bắt buộc';
    if (!form.serial_number.trim()) next.serial_number = 'Số serial bắt buộc';
    if (Number(form.initial_reading) < 0) next.initial_reading = 'Chỉ số ban đầu phải >= 0';
    setErrors(next);
    if (Object.keys(next).length > 0) return;

    setSubmitting(true);
    try {
      if (editing) {
        const res = await meterApi.update(editing.id, form);
        setMeters((prev) => prev.map((m) => (m.id === editing.id ? res.data : m)));
        showToast({ title: 'Cập nhật đồng hồ thành công', message: `Đã lưu đồng hồ ${form.code}` });
      } else {
        const res = await meterApi.create(form);
        setMeters((prev) => [res.data, ...prev]);
        showToast({ title: 'Thêm đồng hồ thành công', message: `Đã tạo đồng hồ ${form.code}` });
      }
      setModalOpen(false);
    } catch (err) {
      showToast({ title: 'Thao tác thất bại', message: err.message, type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleReplace = async (e) => {
    e.preventDefault();
    if (!replaceTarget) return;
    setSubmitting(true);
    try {
      await meterApi.replace(replaceTarget.id, replaceForm);
      showToast({
        title: 'Thay thế đồng hồ thành công',
        message: `Đã chuyển ${replaceTarget.code} sang đồng hồ mới ${replaceForm.new_code}`,
      });
      setReplaceTarget(null);
      loadAll();
    } catch (err) {
      showToast({ title: 'Không thể thay đồng hồ', message: err.message, type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const columns = [
    { key: 'code', label: 'Mã đồng hồ', render: (r) => <span className="font-semibold text-[#0284C7]">{r.code}</span> },
    { key: 'serial_number', label: 'Số Serial' },
    { key: 'customer_name', label: 'Khách hàng sử dụng', render: (r) => <span className="font-medium">{r.customer_name}</span> },
    { key: 'installed_at', label: 'Ngày lắp đặt', render: (r) => formatDate(r.installed_at) },
    { key: 'last_reading', label: 'Chỉ số hiện tại', align: 'right', render: (r) => `${r.last_reading ?? r.initial_reading} m³` },
    { key: 'status', label: 'Trạng thái', render: (r) => <StatusBadge status={r.status} /> },
    {
      key: 'actions',
      label: 'Thao tác',
      align: 'right',
      render: (r) => (
        <ActionMenu
          items={[
            { label: 'Chi tiết & Lịch sử', icon: Eye, onClick: () => openDetail(r) },
            { label: 'Chỉnh sửa thông tin', icon: Pencil, onClick: () => openEdit(r) },
            {
              label: 'Thay thế đồng hồ',
              icon: RefreshCw,
              disabled: r.status === 'replaced' || r.status === 'inactive',
              onClick: () => openReplace(r),
            },
          ]}
        />
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý đồng hồ nước"
        description="Theo dõi số serial, chỉ số hiện tại, lịch sử ghi chỉ số và quy trình thay thế đồng hồ."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Đồng hồ nước' }]}
        actions={
          <Button onClick={openCreate}>
            <Plus className="w-4 h-4" />
            Thêm đồng hồ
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
        searchPlaceholder="Tìm theo mã ĐH, serial hoặc khách hàng..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} className="w-44">
            <option value="all">Tất cả trạng thái</option>
            <option value="active">Đang hoạt động</option>
            <option value="broken">Hỏng đồng hồ</option>
            <option value="replaced">Đã thay thế</option>
            <option value="inactive">Ngừng hoạt động</option>
          </Select>
        }
      />

      {/* Detail & Replacement History Modal */}
      <Modal
        open={Boolean(detail)}
        onClose={() => setDetail(null)}
        title={`Chi tiết đồng hồ – ${detail?.code || ''}`}
        subtitle={`Khách hàng: ${detail?.customer_name || ''} • Serial: ${detail?.serial_number || ''}`}
        size="lg"
        footer={<Button onClick={() => setDetail(null)}>Đóng</Button>}
      >
        {detail && (
          <div className="space-y-4 text-xs">
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 p-3.5 rounded-xl bg-slate-50 border border-slate-200/70">
              <div><p className="text-[#64748B]">Ngày lắp</p><p className="font-semibold mt-0.5">{formatDate(detail.installed_at)}</p></div>
              <div><p className="text-[#64748B]">Chỉ số đầu</p><p className="font-semibold mt-0.5">{detail.initial_reading} m³</p></div>
              <div><p className="text-[#64748B]">Chỉ số hiện tại</p><p className="font-semibold text-[#0284C7] mt-0.5">{detail.last_reading} m³</p></div>
              <div><p className="text-[#64748B]">Trạng thái</p><div className="mt-0.5"><StatusBadge status={detail.status} /></div></div>
            </div>

            <div>
              <h4 className="font-semibold text-[#0F172A] mb-2">Lịch sử thay thế ({detail.replacements?.length || 0})</h4>
              <div className="border border-slate-200 rounded-xl divide-y divide-slate-100">
                {(detail.replacements || []).length === 0 ? (
                  <p className="p-3 text-[#64748B]">Chưa có lịch sử thay thế.</p>
                ) : (
                  detail.replacements.map((rep) => (
                    <div key={rep.id} className="px-3.5 py-2.5 flex justify-between">
                      <span>{rep.old_meter_code} → <strong className="text-[#0284C7]">{rep.new_meter_code}</strong> ({rep.reason})</span>
                      <span className="text-[#64748B]">{formatDate(rep.replaced_at)}</span>
                    </div>
                  ))
                )}
              </div>
            </div>

            <div>
              <h4 className="font-semibold text-[#0F172A] mb-2">Lịch sử ghi chỉ số ({detail.readings?.length || 0})</h4>
              <div className="border border-slate-200 rounded-xl divide-y divide-slate-100">
                {(detail.readings || []).length === 0 ? (
                  <p className="p-3 text-[#64748B]">Chưa có bản ghi chỉ số.</p>
                ) : (
                  detail.readings.map((r) => (
                    <div key={r.id} className="px-3.5 py-2.5 flex justify-between">
                      <span>Kỳ {r.period}: {r.previous_reading} → {r.current_reading}</span>
                      <span className="font-semibold text-[#0284C7]">{formatVolume(r.consumption)}</span>
                    </div>
                  ))
                )}
              </div>
            </div>
          </div>
        )}
      </Modal>

      {/* Replace Meter Modal */}
      <Modal
        open={Boolean(replaceTarget)}
        onClose={() => setReplaceTarget(null)}
        title={`Thay thế đồng hồ ${replaceTarget?.code || ''}`}
        subtitle="Bảo toàn lịch sử chỉ số đồng hồ cũ và gắn đồng hồ mới cho khách hàng."
        footer={
          <>
            <Button variant="outline" onClick={() => setReplaceTarget(null)} disabled={submitting}>Hủy</Button>
            <Button onClick={handleReplace} loading={submitting}>Xác nhận thay đồng hồ</Button>
          </>
        }
      >
        <form onSubmit={handleReplace} className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <FormField label="Mã đồng hồ mới" required>
            <Input value={replaceForm.new_code} onChange={(e) => setReplaceForm({ ...replaceForm, new_code: e.target.value })} />
          </FormField>
          <FormField label="Số Serial mới" required>
            <Input value={replaceForm.new_serial_number} onChange={(e) => setReplaceForm({ ...replaceForm, new_serial_number: e.target.value })} />
          </FormField>
          <FormField label="Chỉ số chốt đồng hồ cũ (m³)">
            <Input type="number" min="0" value={replaceForm.old_meter_final_reading} onChange={(e) => setReplaceForm({ ...replaceForm, old_meter_final_reading: e.target.value })} />
          </FormField>
          <FormField label="Chỉ số ban đầu đồng hồ mới (m³)">
            <Input type="number" min="0" value={replaceForm.new_meter_initial_reading} onChange={(e) => setReplaceForm({ ...replaceForm, new_meter_initial_reading: e.target.value })} />
          </FormField>
          <div className="sm:col-span-2">
            <FormField label="Lý do thay thế">
              <Input value={replaceForm.reason} onChange={(e) => setReplaceForm({ ...replaceForm, reason: e.target.value })} />
            </FormField>
          </div>
        </form>
      </Modal>

      {/* Create / Edit Modal */}
      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật đồng hồ nước' : 'Thêm đồng hồ nước mới'}
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)} disabled={submitting}>Hủy</Button>
            <Button onClick={handleSave} loading={submitting}>{editing ? 'Lưu thay đổi' : 'Thêm đồng hồ'}</Button>
          </>
        }
      >
        <form onSubmit={handleSave} className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <FormField label="Mã đồng hồ" required error={errors.code}>
            <Input value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value })} error={errors.code} />
          </FormField>
          <FormField label="Số Serial" required error={errors.serial_number}>
            <Input value={form.serial_number} onChange={(e) => setForm({ ...form, serial_number: e.target.value })} error={errors.serial_number} />
          </FormField>
          <div className="sm:col-span-2">
            <FormField label="Khách hàng sử dụng" required>
              <Select value={form.customer_id} onChange={(e) => setForm({ ...form, customer_id: Number(e.target.value) })}>
                {customers.map((c) => (
                  <option key={c.id} value={c.id}>{c.code} – {c.full_name}</option>
                ))}
              </Select>
            </FormField>
          </div>
          <FormField label="Ngày lắp đặt" required>
            <Input type="date" value={form.installed_at} onChange={(e) => setForm({ ...form, installed_at: e.target.value })} />
          </FormField>
          <FormField label="Chỉ số ban đầu (m³)" error={errors.initial_reading}>
            <Input type="number" min="0" value={form.initial_reading} onChange={(e) => setForm({ ...form, initial_reading: Number(e.target.value) })} error={errors.initial_reading} />
          </FormField>
          <FormField label="Trạng thái">
            <Select value={form.status} onChange={(e) => setForm({ ...form, status: e.target.value })}>
              <option value="active">Đang hoạt động</option>
              <option value="broken">Hỏng đồng hồ</option>
              <option value="replaced">Đã thay thế</option>
              <option value="inactive">Ngừng hoạt động</option>
            </Select>
          </FormField>
          <FormField label="Ghi chú kỹ thuật">
            <Input value={form.note} onChange={(e) => setForm({ ...form, note: e.target.value })} />
          </FormField>
        </form>
      </Modal>
    </div>
  );
}
