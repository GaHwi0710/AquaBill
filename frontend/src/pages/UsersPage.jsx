import React, { useState, useCallback, useEffect } from 'react';
import { Plus, Pencil, Power } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Badge } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { INITIAL_USERS } from '../data/mockData';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { userApi } from '../services/api';

const ROLES = [
  { value: 'admin', label: 'Quản trị viên' },
  { value: 'staff', label: 'Nhân viên quản lý' },
  { value: 'reader', label: 'Nhân viên ghi chỉ số' },
  { value: 'accountant', label: 'Nhân viên kế toán' },
  { value: 'manager', label: 'Người quản lý' },
];

export function UsersPage() {
  const { showToast } = useToast();
  const [users, setUsers] = useState(INITIAL_USERS);
  const [loading, setLoading] = useState(false);
  const [roleFilter, setRoleFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [confirmTarget, setConfirmTarget] = useState(null);
  const [errors, setErrors] = useState({});
  const [form, setForm] = useState({ username: '', full_name: '', email: '', role: 'staff', status: 'active' });

  useEffect(() => {
    let active = true;
    setLoading(true);
    userApi
      .list()
      .then((res) => {
        if (active && Array.isArray(res.data)) setUsers(res.data);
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
      const matchQ =
        !q ||
        item.username.toLowerCase().includes(q) ||
        item.full_name.toLowerCase().includes(q) ||
        item.email.toLowerCase().includes(q);
      const matchR = roleFilter === 'all' || item.role === roleFilter;
      return matchQ && matchR;
    },
    [roleFilter]
  );

  const table = useDataTable(users, { pageSize: 6, filterFn });

  const openCreate = () => {
    setEditing(null);
    setForm({ username: '', full_name: '', email: '', role: 'staff', status: 'active' });
    setErrors({});
    setModalOpen(true);
  };

  const openEdit = (row) => {
    setEditing(row);
    setForm({ username: row.username, full_name: row.full_name, email: row.email, role: row.role, status: row.status });
    setErrors({});
    setModalOpen(true);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    const next = {};
    if (!form.username.trim()) next.username = 'Tên đăng nhập bắt buộc';
    if (!form.full_name.trim()) next.full_name = 'Họ tên bắt buộc';
    if (!form.email.includes('@')) next.email = 'Email không hợp lệ';
    setErrors(next);
    if (Object.keys(next).length > 0) return;

    const roleLabel = ROLES.find((r) => r.value === form.role)?.label || '';
    if (editing) {
      let updated = { ...editing, ...form, role_label: roleLabel };
      try {
        const res = await userApi.update(editing.id, form);
        if (res?.data) updated = res.data;
      } catch {
        // fallback
      }
      setUsers((prev) => prev.map((u) => (u.id === editing.id ? updated : u)));
      showToast({ title: 'Cập nhật tài khoản thành công', message: form.full_name });
    } else {
      let created = { id: Date.now(), ...form, role_label: roleLabel, last_login: 'Chưa đăng nhập' };
      try {
        const res = await userApi.create(form);
        if (res?.data) created = res.data;
      } catch {
        // fallback
      }
      setUsers((prev) => [created, ...prev]);
      showToast({ title: 'Tạo tài khoản thành công', message: `Đã tạo tài khoản ${form.username}` });
    }
    setModalOpen(false);
  };

  const handleToggle = async () => {
    if (!confirmTarget) return;
    const nextStatus = confirmTarget.status === 'active' ? 'inactive' : 'active';
    try {
      await userApi.update(confirmTarget.id, { status: nextStatus });
    } catch {
      // fallback
    }
    setUsers((prev) => prev.map((u) => (u.id === confirmTarget.id ? { ...u, status: nextStatus } : u)));
    showToast({ title: 'Đã cập nhật trạng thái tài khoản', message: confirmTarget.full_name });
    setConfirmTarget(null);
  };

  const columns = [
    { key: 'username', label: 'Tài khoản', render: (r) => <span className="font-semibold text-[#0284C7]">{r.username}</span> },
    { key: 'full_name', label: 'Họ và tên', render: (r) => <span className="font-medium">{r.full_name}</span> },
    { key: 'email', label: 'Email' },
    { key: 'role_label', label: 'Vai trò', render: (r) => <Badge tone="secondary">{r.role_label}</Badge> },
    { key: 'last_login', label: 'Đăng nhập gần nhất' },
    { key: 'status', label: 'Trạng thái', render: (r) => <StatusBadge status={r.status} /> },
    {
      key: 'actions',
      label: 'Thao tác',
      align: 'right',
      render: (r) => (
        <div className="flex items-center justify-end gap-1">
          <Button variant="ghost" size="icon" onClick={() => openEdit(r)}>
            <Pencil className="w-4 h-4" />
          </Button>
          <Button variant="ghost" size="icon" onClick={() => setConfirmTarget(r)}>
            <Power className="w-4 h-4" />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý tài khoản & Phân quyền"
        description="Quản lý nhân sự truy cập hệ thống AquaBill theo 5 nhóm vai trò nghiệp vụ."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Quản lý tài khoản' }]}
        actions={
          <Button onClick={openCreate}>
            <Plus className="w-4 h-4" />
            Thêm tài khoản
          </Button>
        }
      />

      <DataTable
        columns={columns}
        data={table.pagedData}
        loading={loading}
        searchValue={table.search}
        onSearchChange={table.setSearch}
        searchPlaceholder="Tìm theo tài khoản, họ tên, email..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <Select value={roleFilter} onChange={(e) => setRoleFilter(e.target.value)} className="w-48">
            <option value="all">Tất cả vai trò</option>
            {ROLES.map((r) => (
              <option key={r.value} value={r.value}>
                {r.label}
              </option>
            ))}
          </Select>
        }
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Chỉnh sửa tài khoản' : 'Thêm tài khoản mới'}
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              Hủy
            </Button>
            <Button onClick={handleSave}>Lưu tài khoản</Button>
          </>
        }
      >
        <form onSubmit={handleSave} className="space-y-4">
          <FormField label="Tên đăng nhập" required error={errors.username}>
            <Input
              value={form.username}
              onChange={(e) => setForm({ ...form, username: e.target.value })}
              disabled={Boolean(editing)}
              error={errors.username}
            />
          </FormField>
          <FormField label="Họ và tên" required error={errors.full_name}>
            <Input value={form.full_name} onChange={(e) => setForm({ ...form, full_name: e.target.value })} error={errors.full_name} />
          </FormField>
          <FormField label="Email" required error={errors.email}>
            <Input value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} error={errors.email} />
          </FormField>
          <FormField label="Vai trò phân quyền" required>
            <Select value={form.role} onChange={(e) => setForm({ ...form, role: e.target.value })}>
              {ROLES.map((r) => (
                <option key={r.value} value={r.value}>
                  {r.label}
                </option>
              ))}
            </Select>
          </FormField>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(confirmTarget)}
        onClose={() => setConfirmTarget(null)}
        onConfirm={handleToggle}
        title="Thay đổi trạng thái tài khoản"
        message={`Xác nhận ${confirmTarget?.status === 'active' ? 'khóa' : 'mở khóa'} tài khoản "${confirmTarget?.username}"?`}
        confirmText="Xác nhận"
      />
    </div>
  );
}
