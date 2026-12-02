import React, { useState, useCallback, useEffect, useMemo } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Plus, Pencil, Power, Eye, Users, UserCheck, UserX } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { StatCard } from '../components/shared/StatCard';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { CUSTOMER_TYPES } from '../data/mockData';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { customerApi } from '../services/api';
import { formatDate, formatCurrency, formatVolume } from '../utils/format';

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
  const [customers, setCustomers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [typeFilter, setTypeFilter] = useState('all');
  const [statusFilter, setStatusFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState(null);
  const [form, setForm] = useState(EMPTY_FORM);
  const [errors, setErrors] = useState({});
  const [saving, setSaving] = useState(false);
  const [confirmTarget, setConfirmTarget] = useState(null);
  const [profile, setProfile] = useState(null);

  const loadCustomers = useCallback(() => {
    setLoading(true);
    setLoadError('');
    customerApi
      .list()
      .then((res) => setCustomers(res.data || []))
      .catch((err) => setLoadError(err.message))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadCustomers();
  }, [loadCustomers]);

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

  const stats = useMemo(
    () => ({
      total: customers.length,
      active: customers.filter((c) => c.status === 'active').length,
      inactive: customers.filter((c) => c.status !== 'active').length,
    }),
    [customers]
  );

  const openProfile = async (row) => {
    try {
      const res = await customerApi.getById(row.id);
      setProfile(res.data);
    } catch (err) {
      showToast({ title: 'Không thể tải hồ sơ', message: err.message, type: 'error' });
    }
  };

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
    setSaving(true);
    try {
      if (editing) {
        const res = await customerApi.update(editing.id, form);
        setCustomers((prev) => prev.map((c) => (c.id === editing.id ? res.data : c)));
        showToast({ title: 'Cập nhật thành công', message: `Đã lưu thông tin khách hàng ${form.full_name}` });
      } else {
        const res = await customerApi.create(form);
        setCustomers((prev) => [res.data, ...prev]);
        showToast({ title: 'Thêm khách hàng thành công', message: `Đã tạo hồ sơ ${form.full_name}` });
      }
      setModalOpen(false);
    } catch (err) {
      showToast({ title: 'Thao tác thất bại', message: err.message, type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  const handleToggleStatus = async () => {
    if (!confirmTarget) return;
    const nextStatus = confirmTarget.status === 'active' ? 'inactive' : 'active';
    try {
      const res = await customerApi.update(confirmTarget.id, { status: nextStatus });
      setCustomers((prev) => prev.map((c) => (c.id === confirmTarget.id ? res.data : c)));
      showToast({
        title: 'Đã cập nhật trạng thái',
        message: `Khách hàng ${confirmTarget.full_name} hiện ${nextStatus === 'active' ? 'đang hoạt động' : 'ngừng hoạt động'}`,
      });
    } catch (err) {
      showToast({ title: 'Không thể cập nhật', message: err.message, type: 'error' });
    } finally {
      setConfirmTarget(null);
    }
  };

  const columns = [
    { key: 'code', label: 'Mã KH', render: (r) => <span className="font-semibold text-[#0284C7]">{r.code}</span> },
    {
      key: 'full_name',
      label: 'Khách hàng',
      render: (r) => (
        <div>
          <p className="font-medium text-[#0F172A]">{r.full_name}</p>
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
          <Button variant="ghost" size="icon" onClick={() => openProfile(r)} title="Xem hồ sơ chi tiết">
            <Eye className="w-4 h-4" />
          </Button>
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
        description="Quản lý hồ sơ khách hàng, đồng hồ liên kết, lịch sử hóa đơn và thanh toán."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Khách hàng' }]}
        actions={
          <Button onClick={openCreate}>
            <Plus className="w-4 h-4" />
            Thêm khách hàng
          </Button>
        }
      />

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 mb-6">
        <StatCard title="Tổng khách hàng" value={stats.total} icon={Users} tone="primary" />
        <StatCard title="Đang hoạt động" value={stats.active} icon={UserCheck} tone="success" />
        <StatCard title="Ngừng hoạt động" value={stats.inactive} icon={UserX} tone="warning" />
      </div>

      <DataTable
        columns={columns}
        data={table.pagedData}
        loading={loading}
        error={loadError}
        onRetry={loadCustomers}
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

      {/* Profile Modal */}
      <Modal
        open={Boolean(profile)}
        onClose={() => setProfile(null)}
        title={`Hồ sơ khách hàng – ${profile?.full_name || ''}`}
        subtitle={`${profile?.code || ''} • ${profile?.customer_type_name || ''}`}
        size="lg"
        footer={<Button onClick={() => setProfile(null)}>Đóng</Button>}
      >
        {profile && (
          <div className="space-y-5 text-xs">
            <div className="grid grid-cols-2 sm:grid-cols-3 gap-3 p-3.5 rounded-xl bg-slate-50 border border-slate-200/70">
              <div>
                <p className="text-[#64748B]">Điện thoại</p>
                <p className="font-semibold text-[#0F172A] mt-0.5">{profile.phone}</p>
              </div>
              <div>
                <p className="text-[#64748B]">Email</p>
                <p className="font-semibold text-[#0F172A] mt-0.5">{profile.email || '—'}</p>
              </div>
              <div>
                <p className="text-[#64748B]">Trạng thái</p>
                <div className="mt-0.5"><StatusBadge status={profile.status} /></div>
              </div>
              <div className="col-span-2 sm:col-span-3">
                <p className="text-[#64748B]">Địa chỉ cấp nước</p>
                <p className="font-medium text-[#0F172A] mt-0.5">{profile.address}</p>
              </div>
            </div>

            <div>
              <h4 className="font-semibold text-[#0F172A] mb-2">Đồng hồ liên kết ({profile.meters?.length || 0})</h4>
              <div className="border border-slate-200 rounded-xl divide-y divide-slate-100">
                {(profile.meters || []).length === 0 ? (
                  <p className="p-3 text-[#64748B]">Chưa gắn đồng hồ nào.</p>
                ) : (
                  profile.meters.map((m) => (
                    <div key={m.id} className="px-3.5 py-2.5 flex items-center justify-between">
                      <div>
                        <span className="font-semibold text-[#0284C7]">{m.code}</span>
                        <span className="text-[#64748B] ml-2">({m.serial_number})</span>
                      </div>
                      <div className="flex items-center gap-3">
                        <span>Chỉ số: <strong>{m.last_reading ?? m.initial_reading} m³</strong></span>
                        <StatusBadge status={m.status} />
                      </div>
                    </div>
                  ))
                )}
              </div>
            </div>

            <div>
              <h4 className="font-semibold text-[#0F172A] mb-2">Lịch sử hóa đơn ({profile.invoices?.length || 0})</h4>
              <div className="border border-slate-200 rounded-xl divide-y divide-slate-100">
                {(profile.invoices || []).length === 0 ? (
                  <p className="p-3 text-[#64748B]">Chưa phát sinh hóa đơn.</p>
                ) : (
                  profile.invoices.map((inv) => (
                    <div key={inv.id} className="px-3.5 py-2.5 flex items-center justify-between">
                      <div>
                        <span className="font-semibold text-[#0F172A]">{inv.invoice_code}</span>
                        <span className="text-[#64748B] ml-2">Kỳ {inv.period} • {formatVolume(inv.consumption)}</span>
                      </div>
                      <div className="flex items-center gap-3">
                        <span className="font-semibold">{formatCurrency(inv.total_amount)}</span>
                        <StatusBadge status={inv.status} />
                      </div>
                    </div>
                  ))
                )}
              </div>
            </div>

            <div>
              <h4 className="font-semibold text-[#0F172A] mb-2">Lịch sử thanh toán ({profile.payments?.length || 0})</h4>
              <div className="border border-slate-200 rounded-xl divide-y divide-slate-100">
                {(profile.payments || []).length === 0 ? (
                  <p className="p-3 text-[#64748B]">Chưa có giao dịch thanh toán.</p>
                ) : (
                  profile.payments.map((p) => (
                    <div key={p.id} className="px-3.5 py-2.5 flex items-center justify-between">
                      <div>
                        <span className="font-semibold text-[#0284C7]">{p.transaction_code}</span>
                        <span className="text-[#64748B] ml-2">{p.paid_at}</span>
                      </div>
                      <span className="font-semibold text-[#16A34A]">{formatCurrency(p.amount)}</span>
                    </div>
                  ))
                )}
              </div>
            </div>
          </div>
        )}
      </Modal>

      {/* Create/Edit Modal */}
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
            <Button onClick={handleSave} disabled={saving}>
              {saving ? 'Đang lưu...' : editing ? 'Lưu thay đổi' : 'Tạo khách hàng'}
            </Button>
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
