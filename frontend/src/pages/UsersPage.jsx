import React, { useState, useCallback, useEffect } from 'react';
import { Plus, Pencil, Power, KeyRound } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Badge } from '../components/ui/Badge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { ActionMenu } from '../components/ui/ActionMenu';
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
  const [users, setUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [roleFilter, setRoleFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [confirmTarget, setConfirmTarget] = useState(null);
  const [resetTarget, setResetTarget] = useState(null);
  const [newPassword, setNewPassword] = useState('123456');
  const [errors, setErrors] = useState({});
  const [submitting, setSubmitting] = useState(false);
  const [form, setForm] = useState({ username: '', full_name: '', email: '', role: 'staff', password: '' });

  const loadUsers = useCallback(() => {
    setLoading(true);
    setLoadError('');
    userApi
      .list()
      .then((res) => setUsers(res.data || []))
      .catch((err) => setLoadError(err.message))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadUsers();
  }, [loadUsers]);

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
    setForm({ username: '', full_name: '', email: '', role: 'staff', password: '123456' });
    setErrors({});
    setModalOpen(true);
  };

  const openEdit = (row) => {
    setEditing(row);
    setForm({ username: row.username, full_name: row.full_name, email: row.email, role: row.role, password: '' });
    setErrors({});
    setModalOpen(true);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    const next = {};
    if (!form.username.trim()) next.username = 'Tên đăng nhập bắt buộc';
    if (!form.full_name.trim()) next.full_name = 'Họ tên bắt buộc';
    if (!form.email.includes('@')) next.email = 'Email không hợp lệ';
    if (!editing && (!form.password || form.password.length < 4)) next.password = 'Mật khẩu tối thiểu 4 ký tự';
    setErrors(next);
    if (Object.keys(next).length > 0) return;

    setSubmitting(true);
    try {
      if (editing) {
        const res = await userApi.update(editing.id, { full_name: form.full_name, email: form.email, role: form.role });
        setUsers((prev) => prev.map((u) => (u.id === editing.id ? res.data : u)));
        showToast({ title: 'Cập nhật tài khoản thành công', message: form.full_name });
      } else {
        const res = await userApi.create(form);
        setUsers((prev) => [res.data, ...prev]);
        showToast({ title: 'Tạo tài khoản thành công', message: `Đã tạo tài khoản ${form.username}` });
      }
      setModalOpen(false);
    } catch (err) {
      showToast({ title: 'Thao tác thất bại', message: err.message, type: 'error' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleToggle = async () => {
    if (!confirmTarget) return;
    const nextStatus = confirmTarget.status === 'active' ? 'inactive' : 'active';
    try {
      const res = await userApi.update(confirmTarget.id, { status: nextStatus });
      setUsers((prev) => prev.map((u) => (u.id === confirmTarget.id ? res.data : u)));
      showToast({ title: 'Đã cập nhật trạng thái tài khoản', message: confirmTarget.full_name });
    } catch (err) {
      showToast({ title: 'Không thể cập nhật', message: err.message, type: 'error' });
    } finally {
      setConfirmTarget(null);
    }
  };

  const handleResetPassword = async (e) => {
    e.preventDefault();
    if (!resetTarget) return;
    try {
      await userApi.resetPassword(resetTarget.id, newPassword);
      showToast({ title: 'Đặt lại mật khẩu thành công', message: `Tài khoản ${resetTarget.username} đã được cập nhật mật khẩu` });
      setResetTarget(null);
    } catch (err) {
      showToast({ title: 'Lỗi đặt lại mật khẩu', message: err.message, type: 'error' });
    }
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
        <ActionMenu
          items={[
            { label: 'Chỉnh sửa thông tin', icon: Pencil, onClick: () => openEdit(r) },
            {
              label: 'Đặt lại mật khẩu',
              icon: KeyRound,
              onClick: () => {
                setResetTarget(r);
                setNewPassword('123456');
              },
            },
            {
              label: r.status === 'active' ? 'Khóa tài khoản' : 'Mở khóa tài khoản',
              icon: Power,
              danger: r.status === 'active',
              onClick: () => setConfirmTarget(r),
            },
          ]}
        />
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý tài khoản & Phân quyền"
        description="Quản lý nhân sự theo 5 vai trò RBAC, đặt lại mật khẩu và khóa tài khoản."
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
        error={loadError}
        onRetry={loadUsers}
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
              <option key={r.value} value={r.value}>{r.label}</option>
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
            <Button variant="outline" onClick={() => setModalOpen(false)} disabled={submitting}>Hủy</Button>
            <Button onClick={handleSave} loading={submitting}>Lưu tài khoản</Button>
          </>
        }
      >
        <form onSubmit={handleSave} className="space-y-4">
          <FormField label="Tên đăng nhập" required error={errors.username}>
            <Input value={form.username} onChange={(e) => setForm({ ...form, username: e.target.value })} disabled={Boolean(editing)} error={errors.username} />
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
                <option key={r.value} value={r.value}>{r.label}</option>
              ))}
            </Select>
          </FormField>
          {!editing && (
            <FormField label="Mật khẩu khởi tạo" required error={errors.password}>
              <Input type="password" value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} error={errors.password} />
            </FormField>
          )}
        </form>
      </Modal>

      <Modal
        open={Boolean(resetTarget)}
        onClose={() => setResetTarget(null)}
        title={`Đặt lại mật khẩu – ${resetTarget?.username || ''}`}
        size="sm"
        footer={
          <>
            <Button variant="outline" onClick={() => setResetTarget(null)}>Hủy</Button>
            <Button onClick={handleResetPassword}>Cập nhật mật khẩu</Button>
          </>
        }
      >
        <form onSubmit={handleResetPassword}>
          <FormField label="Mật khẩu mới" required>
            <Input type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} />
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
