import React, { useState, useCallback, useEffect } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Plus, Pencil, Power } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { INITIAL_CUSTOMERS, CUSTOMER_TYPES } from '../data/mockData';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { customerApi } from '../services/api';
import { formatDate } from '../utils/format';

const EMPTY_FORM = {
  code: '',
  full_name: '',
  phone: '',
  email: '',
  address: '',
  customer_type_id: 1,
  status: 'active',
};

export function CustomersPage() {
  const [searchParams] = useSearchParams();
  const { showToast } = useToast();
  const [customers, setCustomers] = useState(INITIAL_CUSTOMERS);
  const [loading, setLoading] = useState(false);
  const [typeFilter, setTypeFilter] = useState('all');
  const [statusFilter, setStatusFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [form, setForm] = useState(EMPTY_FORM);
  const [errors, setErrors] = useState({});
  const [confirmTarget, setConfirmTarget] = useState(null);

  useEffect(() => {
    let active = true;
    setLoading(true);
    customerApi
      .list()
      .then((res) => {
        if (active && Array.isArray(res.data)) setCustomers(res.data);
      })
      .catch(() => {})
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  const filterFn = useCallback(
    (item, q) => {
      const matchQuery =
        !q ||
        item.code.toLowerCase().includes(q) ||
        item.full_name.toLowerCase().includes(q) ||
        item.phone.toLowerCase().includes(q);
      const matchType = typeFilter === 'all' || String(item.customer_type_id) === typeFilter;
      const matchStatus = statusFilter === 'all' || item.status === statusFilter;
      return matchQuery && matchType && matchStatus;
    },
    [typeFilter, statusFilter]
  );

  const table = useDataTable(customers, { pageSize: 6, filterFn });

  useEffect(() => {
    const q = searchParams.get('q');
    if (q) table.setSearch(q);
  }, [searchParams]);

  const openCreate = () => {
    setEditing(null);
    setForm({
      ...EMPTY_FORM,
      code: `KH-${String(customers.length + 1).padStart(3, '0')}`,
    });
    setErrors({});
    setModalOpen(true);
  };

  const openEdit = (row) => {
    setEditing(row);
    setForm({
      code: row.code,
      full_name: row.full_name,
      phone: row.phone,
      email: row.email || '',
      address: row.address,
      customer_type_id: row.customer_type_id,
      status: row.status,
    });
    setErrors({});
    setModalOpen(true);
  };

  const validate = () => {
    const next = {};
    if (!form.code.trim()) next.code = 'Mã khách hàng là bắt buộc';
    if (!form.full_name.trim()) next.full_name = 'Họ tên khách hàng là bắt buộc';
    if (!/^[0-9]{9,11}$/.test(form.phone.trim())) next.phone = 'Số điện thoại gồm 9–11 chữ số';
    if (!form.address.trim()) next.address = 'Địa chỉ sử dụng nước là bắt buộc';
    setErrors(next);
    return Object.keys(next).length === 0;
  };

  const handleSave = async (e) => {
    e.preventDefault();
    if (!validate()) return;
    const typeName = CUSTOMER_TYPES.find((t) => t.id === Number(form.customer_type_id))?.name || '';

    if (editing) {
      let updatedRow = { ...editing, ...form, customer_type_id: Number(form.customer_type_id), customer_type_name: typeName };
      try {
        const res = await customerApi.update(editing.id, form);
        if (res?.data) updatedRow = res.data;
      } catch {
        // fallback local update
      }
      setCustomers((prev) => prev.map((c) => (c.id === editing.id ? updatedRow : c)));
      showToast({ title: 'Cập nhật thành công', message: `Đã lưu thông tin khách hàng ${form.full_name}` });
    } else {
      let created = {
        id: Date.now(),
        ...form,
        customer_type_id: Number(form.customer_type_id),
        customer_type_name: typeName,
        registered_at: new Date().toISOString().slice(0, 10),
      };
      try {
        const res = await customerApi.create(form);
        if (res?.data) created = res.data;
      } catch {
        // fallback local create
      }
      setCustomers((prev) => [created, ...prev]);
      showToast({ title: 'Thêm khách hàng thành công', message: `Đã tạo hồ sơ ${form.full_name}` });
    }
    setModalOpen(false);
  };

  const handleToggleStatus = async () => {
    if (!confirmTarget) return;
    const nextStatus = confirmTarget.status === 'active' ? 'inactive' : 'active';
    try {
      await customerApi.update(confirmTarget.id, { status: nextStatus });
    } catch {
      // fallback
    }
    setCustomers((prev) => prev.map((c) => (c.id === confirmTarget.id ? { ...c, status: nextStatus } : c)));
    showToast({
      title: 'Đã cập nhật trạng thái',
      message: `Khách hàng ${confirmTarget.full_name} hiện ${nextStatus === 'active' ? 'đang hoạt động' : 'ngừng hoạt động'}`,
    });
    setConfirmTarget(null);
  };

  const columns = [
    { key: 'code', label: 'Mã KH', render: (r) => <span className="font-semibold text-[#0284C7]">{r.code}</span> },
    {
      key: 'full_name',
      label: 'Khách hàng',
      render: (r) => (
        <div>
          <p className="font-medium text-[#172B3A]">{r.full_name}</p>
          <p className="text-xs text-[#64748B] truncate max-w-xs">{r.address}</p>
        </div>
      ),
    },
    { key: 'phone', label: 'Điện thoại' },
    { key: 'customer_type_name', label: 'Nhóm KH' },
    { key: 'registered_at', label: 'Ngày đăng ký', render: (r) => formatDate(r.registered_at) },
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
            onClick={() => setConfirmTarget(r)}
            title={r.status === 'active' ? 'Ngừng hoạt động' : 'Kích hoạt lại'}
          >
            <Power className="w-4 h-4" />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý khách hàng"
        description="Quản lý hồ sơ khách hàng sử dụng nước sạch, phân loại nhóm và trạng thái hợp đồng."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Khách hàng' }]}
        actions={
          <Button onClick={openCreate}>
            <Plus className="w-4 h-4" />
            Thêm khách hàng
          </Button>
        }
      />

      <DataTable
        columns={columns}
        data={table.pagedData}
        loading={loading}
        searchValue={table.search}
        onSearchChange={table.setSearch}
        searchPlaceholder="Tìm theo mã KH, tên hoặc SĐT..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <>
            <Select value={typeFilter} onChange={(e) => setTypeFilter(e.target.value)} className="w-44">
              <option value="all">Tất cả nhóm KH</option>
              {CUSTOMER_TYPES.map((t) => (
                <option key={t.id} value={String(t.id)}>
                  {t.name}
                </option>
              ))}
            </Select>
            <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} className="w-40">
              <option value="all">Mọi trạng thái</option>
              <option value="active">Đang hoạt động</option>
              <option value="inactive">Ngừng hoạt động</option>
            </Select>
          </>
        }
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Chỉnh sửa thông tin khách hàng' : 'Thêm khách hàng mới'}
        subtitle="Điền đầy đủ thông tin định danh và địa chỉ lắp đặt cấp nước."
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              Hủy
            </Button>
            <Button onClick={handleSave}>{editing ? 'Lưu thay đổi' : 'Tạo khách hàng'}</Button>
          </>
        }
      >
        <form onSubmit={handleSave} className="grid grid-cols-1 sm:grid-cols-2 gap-4">
          <FormField label="Mã khách hàng" required error={errors.code}>
            <Input value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value })} error={errors.code} />
          </FormField>
          <FormField label="Nhóm khách hàng" required>
            <Select
              value={form.customer_type_id}
              onChange={(e) => setForm({ ...form, customer_type_id: Number(e.target.value) })}
            >
              {CUSTOMER_TYPES.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.name}
                </option>
              ))}
            </Select>
          </FormField>
          <div className="sm:col-span-2">
            <FormField label="Họ và tên / Tên đơn vị" required error={errors.full_name}>
              <Input
                value={form.full_name}
                onChange={(e) => setForm({ ...form, full_name: e.target.value })}
                error={errors.full_name}
              />
            </FormField>
          </div>
          <FormField label="Số điện thoại" required error={errors.phone}>
            <Input value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} error={errors.phone} />
          </FormField>
          <FormField label="Email">
            <Input value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
          </FormField>
          <div className="sm:col-span-2">
            <FormField label="Địa chỉ sử dụng nước" required error={errors.address}>
              <Input
                value={form.address}
                onChange={(e) => setForm({ ...form, address: e.target.value })}
                error={errors.address}
              />
            </FormField>
          </div>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(confirmTarget)}
        onClose={() => setConfirmTarget(null)}
        onConfirm={handleToggleStatus}
        title="Xác nhận thay đổi trạng thái"
        message={
          confirmTarget?.status === 'active'
            ? `Bạn có chắc chắn muốn ngừng hoạt động khách hàng "${confirmTarget?.full_name}"?`
            : `Kích hoạt lại hoạt động cho khách hàng "${confirmTarget?.full_name}"?`
        }
        confirmText="Xác nhận"
        variant={confirmTarget?.status === 'active' ? 'danger' : 'primary'}
      />
    </div>
  );
}
