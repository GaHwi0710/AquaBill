import React, { useState, useCallback, useEffect } from 'react';
import { Plus, Pencil, Trash2 } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { INITIAL_METERS, INITIAL_CUSTOMERS } from '../data/mockData';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { meterApi, customerApi } from '../services/api';
import { formatDate } from '../utils/format';

export function WaterMetersPage() {
  const { showToast } = useToast();
  const [meters, setMeters] = useState(INITIAL_METERS);
  const [customers, setCustomers] = useState(INITIAL_CUSTOMERS);
  const [loading, setLoading] = useState(false);
  const [statusFilter, setStatusFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [confirmTarget, setConfirmTarget] = useState(null);
  const [errors, setErrors] = useState({});
  const [form, setForm] = useState({
    code: '',
    serial_number: '',
    customer_id: INITIAL_CUSTOMERS[0].id,
    installed_at: new Date().toISOString().slice(0, 10),
    initial_reading: 0,
    status: 'active',
    note: '',
  });

  useEffect(() => {
    let active = true;
    setLoading(true);
    Promise.all([meterApi.list().catch(() => null), customerApi.list().catch(() => null)])
      .then(([mRes, cRes]) => {
        if (!active) return;
        if (Array.isArray(mRes?.data)) setMeters(mRes.data);
        if (Array.isArray(cRes?.data)) setCustomers(cRes.data);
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
      customer_id: customers[0]?.id || 1,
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

  const handleSave = async (e) => {
    e.preventDefault();
    const next = {};
    if (!form.code.trim()) next.code = 'Mã đồng hồ bắt buộc';
    if (!form.serial_number.trim()) next.serial_number = 'Số serial bắt buộc';
    if (Number(form.initial_reading) < 0) next.initial_reading = 'Chỉ số ban đầu phải >= 0';
    setErrors(next);
    if (Object.keys(next).length > 0) return;

    const customerName = customers.find((c) => c.id === Number(form.customer_id))?.full_name || '';

    if (editing) {
      let updated = { ...editing, ...form, customer_id: Number(form.customer_id), customer_name: customerName };
      try {
        const res = await meterApi.update(editing.id, form);
        if (res?.data) updated = res.data;
      } catch {
        // fallback
      }
      setMeters((prev) => prev.map((m) => (m.id === editing.id ? updated : m)));
      showToast({ title: 'Cập nhật đồng hồ thành công', message: `Đã lưu đồng hồ ${form.code}` });
    } else {
      let created = {
        id: Date.now(),
        ...form,
        customer_id: Number(form.customer_id),
        customer_name: customerName,
        last_reading: Number(form.initial_reading),
      };
      try {
        const res = await meterApi.create(form);
        if (res?.data) created = res.data;
      } catch {
        // fallback
      }
      setMeters((prev) => [created, ...prev]);
      showToast({ title: 'Thêm đồng hồ thành công', message: `Đã gắn đồng hồ ${form.code} cho ${customerName}` });
    }
    setModalOpen(false);
  };

  const handleDeactivate = async () => {
    if (!confirmTarget) return;
    try {
      await meterApi.update(confirmTarget.id, { status: 'inactive' });
    } catch {
      // fallback
    }
    setMeters((prev) => prev.map((m) => (m.id === confirmTarget.id ? { ...m, status: 'inactive' } : m)));
    showToast({ title: 'Đã ngừng sử dụng đồng hồ', message: `Đồng hồ ${confirmTarget.code} đã chuyển trạng thái` });
    setConfirmTarget(null);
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
        <div className="flex items-center justify-end gap-1">
          <Button variant="ghost" size="icon" onClick={() => openEdit(r)} title="Chỉnh sửa">
            <Pencil className="w-4 h-4" />
          </Button>
          <Button
            variant="ghost"
            size="icon"
            disabled={r.status === 'inactive'}
            onClick={() => setConfirmTarget(r)}
            title="Ngừng sử dụng"
          >
            <Trash2 className="w-4 h-4" />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý đồng hồ nước"
        description="Theo dõi số serial, khách hàng liên kết, chỉ số ban đầu và tình trạng kỹ thuật đồng hồ."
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
            <option value="inactive">Ngừng hoạt động</option>
          </Select>
        }
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Cập nhật đồng hồ nước' : 'Thêm đồng hồ nước mới'}
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              Hủy
            </Button>
            <Button onClick={handleSave}>{editing ? 'Lưu thay đổi' : 'Thêm đồng hồ'}</Button>
          </>
        }
      >
        <form onSubmit={handleSave} className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <FormField label="Mã đồng hồ" required error={errors.code}>
            <Input value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value })} error={errors.code} />
          </FormField>
          <FormField label="Số Serial" required error={errors.serial_number}>
            <Input
              value={form.serial_number}
              onChange={(e) => setForm({ ...form, serial_number: e.target.value })}
              error={errors.serial_number}
            />
          </FormField>
          <div className="sm:col-span-2">
            <FormField label="Khách hàng sử dụng" required>
              <Select
                value={form.customer_id}
                onChange={(e) => setForm({ ...form, customer_id: Number(e.target.value) })}
              >
                {customers.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.code} – {c.full_name}
                  </option>
                ))}
              </Select>
            </FormField>
          </div>
          <FormField label="Ngày lắp đặt" required>
            <Input type="date" value={form.installed_at} onChange={(e) => setForm({ ...form, installed_at: e.target.value })} />
          </FormField>
          <FormField label="Chỉ số ban đầu (m³)" error={errors.initial_reading}>
            <Input
              type="number"
              min="0"
              value={form.initial_reading}
              onChange={(e) => setForm({ ...form, initial_reading: Number(e.target.value) })}
              error={errors.initial_reading}
            />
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

      <ConfirmDialog
        open={Boolean(confirmTarget)}
        onClose={() => setConfirmTarget(null)}
        onConfirm={handleDeactivate}
        title="Ngừng sử dụng đồng hồ"
        message={`Xác nhận chuyển đồng hồ ${confirmTarget?.code} sang trạng thái Ngừng hoạt động?`}
        confirmText="Ngừng sử dụng"
      />
    </div>
  );
}
