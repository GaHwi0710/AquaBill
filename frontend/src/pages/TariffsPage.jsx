import React, { useState, useCallback, useEffect } from 'react';
import { Plus, Power, Trash2 } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { DataTable } from '../components/shared/DataTable';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Button } from '../components/ui/Button';
import { Select, Input, FormField } from '../components/ui/Input';
import { Modal, ConfirmDialog } from '../components/ui/Modal';
import { INITIAL_TARIFFS, CUSTOMER_TYPES } from '../data/mockData';
import { useDataTable } from '../hooks/useDataTable';
import { useToast } from '../context/ToastContext';
import { tariffApi } from '../services/api';
import { formatCurrency, formatDate } from '../utils/format';

export function TariffsPage() {
  const { showToast } = useToast();
  const [tariffs, setTariffs] = useState(INITIAL_TARIFFS);
  const [loading, setLoading] = useState(false);
  const [statusFilter, setStatusFilter] = useState('all');
  const [modalOpen, setModalOpen] = useState(false);
  const [confirmTarget, setConfirmTarget] = useState(null);
  const [errors, setErrors] = useState({});

  const [form, setForm] = useState({
    code: '',
    name: '',
    customer_type_id: 1,
    tax_rate: 5,
    env_fee_rate: 10,
    effective_from: new Date().toISOString().slice(0, 10),
    tiers: [
      { tier_order: 1, min_usage: 0, max_usage: 10, unit_price: 5000 },
      { tier_order: 2, min_usage: 10, max_usage: '', unit_price: 6500 },
    ],
  });

  // Sync with Backend /api/tariffs when available, silently keep sample data if offline
  useEffect(() => {
    let active = true;
    setLoading(true);
    tariffApi
      .list()
      .then((res) => {
        if (active && Array.isArray(res.data) && res.data.length > 0) {
          setTariffs(res.data);
        }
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
        item.code.toLowerCase().includes(q) ||
        item.name.toLowerCase().includes(q) ||
        (item.customer_type_name || '').toLowerCase().includes(q);
      const matchS = statusFilter === 'all' || item.status === statusFilter;
      return matchQ && matchS;
    },
    [statusFilter]
  );

  const table = useDataTable(tariffs, { pageSize: 6, filterFn });

  const openCreate = () => {
    setForm({
      code: `BG-${Date.now().toString().slice(-4)}`,
      name: '',
      customer_type_id: 1,
      tax_rate: 5,
      env_fee_rate: 10,
      effective_from: new Date().toISOString().slice(0, 10),
      tiers: [
        { tier_order: 1, min_usage: 0, max_usage: 10, unit_price: 5000 },
        { tier_order: 2, min_usage: 10, max_usage: '', unit_price: 6500 },
      ],
    });
    setErrors({});
    setModalOpen(true);
  };

  const addTier = () => {
    const last = form.tiers[form.tiers.length - 1];
    const nextMin = last && last.max_usage !== '' && last.max_usage !== null ? Number(last.max_usage) : 20;
    setForm((prev) => ({
      ...prev,
      tiers: [
        ...prev.tiers,
        { tier_order: prev.tiers.length + 1, min_usage: nextMin, max_usage: '', unit_price: 7000 },
      ],
    }));
  };

  const removeTier = (idx) => {
    if (form.tiers.length <= 1) return;
    setForm((prev) => ({
      ...prev,
      tiers: prev.tiers
        .filter((_, i) => i !== idx)
        .map((t, i) => ({ ...t, tier_order: i + 1 })),
    }));
  };

  const updateTier = (idx, field, val) => {
    setForm((prev) => ({
      ...prev,
      tiers: prev.tiers.map((t, i) => (i === idx ? { ...t, [field]: val } : t)),
    }));
  };

  const handleSave = async (e) => {
    e.preventDefault();
    const next = {};
    if (!form.code.trim()) next.code = 'Mã biểu giá bắt buộc';
    if (!form.name.trim()) next.name = 'Tên biểu giá bắt buộc';

    for (let i = 0; i < form.tiers.length; i += 1) {
      const t = form.tiers[i];
      if (i === 0 && Number(t.min_usage) !== 0) {
        next.tiers = 'Bậc đầu tiên phải bắt đầu từ 0 m³';
        break;
      }
      if (i > 0 && Number(t.min_usage) !== Number(form.tiers[i - 1].max_usage)) {
        next.tiers = `Bậc ${i + 1} phải bắt đầu bằng mức tối đa của bậc ${i}`;
        break;
      }
      if (Number(t.unit_price) < 0) {
        next.tiers = 'Đơn giá không được âm';
        break;
      }
    }

    setErrors(next);
    if (Object.keys(next).length > 0) return;

    const payload = {
      code: form.code.trim(),
      name: form.name.trim(),
      customer_type_id: Number(form.customer_type_id),
      tax_rate: Number(form.tax_rate) / 100,
      env_fee_rate: Number(form.env_fee_rate) / 100,
      effective_from: form.effective_from,
      status: 'active',
      tiers: form.tiers.map((t, i) => ({
        tier_order: i + 1,
        min_usage: Number(t.min_usage),
        max_usage: t.max_usage === '' || t.max_usage === null ? null : Number(t.max_usage),
        unit_price: Number(t.unit_price),
      })),
    };

    const typeName = CUSTOMER_TYPES.find((c) => c.id === payload.customer_type_id)?.name || '';
    try {
      const res = await tariffApi.create(payload);
      setTariffs((prev) => [{ ...res.data, customer_type_name: typeName }, ...prev]);
    } catch {
      setTariffs((prev) => [
        { id: Date.now(), ...payload, customer_type_name: typeName },
        ...prev.map((t) =>
          t.customer_type_id === payload.customer_type_id ? { ...t, status: 'inactive' } : t
        ),
      ]);
    }

    showToast({ title: 'Tạo biểu giá thành công', message: `Đã lưu biểu giá ${payload.name}` });
    setModalOpen(false);
  };

  const handleDeactivate = async () => {
    if (!confirmTarget) return;
    try {
      await tariffApi.deactivate(confirmTarget.id);
    } catch {
      // local state update fallback
    }
    setTariffs((prev) => prev.map((t) => (t.id === confirmTarget.id ? { ...t, status: 'inactive' } : t)));
    showToast({ title: 'Đã ngừng áp dụng biểu giá', message: confirmTarget.name });
    setConfirmTarget(null);
  };

  const columns = [
    { key: 'code', label: 'Mã biểu giá', render: (r) => <span className="font-semibold text-[#0284C7]">{r.code}</span> },
    { key: 'name', label: 'Tên biểu giá', render: (r) => <span className="font-medium">{r.name}</span> },
    { key: 'customer_type_name', label: 'Nhóm áp dụng' },
    {
      key: 'tiers',
      label: 'Các bậc đơn giá',
      render: (r) => (
        <div className="space-y-0.5 text-xs text-[#64748B]">
          {(r.tiers || []).map((t) => (
            <div key={t.tier_order}>
              Bậc {t.tier_order} ({t.min_usage}–{t.max_usage ?? '∞'} m³):{' '}
              <span className="font-medium text-[#172B3A]">{formatCurrency(t.unit_price)}</span>
            </div>
          ))}
        </div>
      ),
    },
    { key: 'effective_from', label: 'Hiệu lực từ', render: (r) => formatDate(r.effective_from) },
    { key: 'status', label: 'Trạng thái', render: (r) => <StatusBadge status={r.status} /> },
    {
      key: 'actions',
      label: 'Thao tác',
      align: 'right',
      render: (r) => (
        <Button
          variant="ghost"
          size="icon"
          disabled={r.status === 'inactive'}
          onClick={() => setConfirmTarget(r)}
          title="Ngừng áp dụng"
        >
          <Power className="w-4 h-4" />
        </Button>
      ),
    },
  ];

  return (
    <div>
      <PageHeader
        title="Quản lý biểu giá nước"
        description="Cấu hình biểu giá lũy tiến theo bậc tiêu thụ, thuế VAT và phí bảo vệ môi trường."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Biểu giá nước' }]}
        actions={
          <Button onClick={openCreate}>
            <Plus className="w-4 h-4" />
            Thêm biểu giá
          </Button>
        }
      />

      <DataTable
        columns={columns}
        data={table.pagedData}
        loading={loading}
        searchValue={table.search}
        onSearchChange={table.setSearch}
        searchPlaceholder="Tìm theo mã, tên biểu giá..."
        page={table.page}
        pageSize={table.pageSize}
        totalItems={table.totalItems}
        onPageChange={table.setPage}
        filters={
          <Select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} className="w-44">
            <option value="all">Tất cả trạng thái</option>
            <option value="active">Đang áp dụng</option>
            <option value="inactive">Ngừng áp dụng</option>
          </Select>
        }
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title="Thêm biểu giá nước bậc thang"
        size="lg"
        footer={
          <>
            <Button variant="outline" onClick={() => setModalOpen(false)}>
              Hủy
            </Button>
            <Button onClick={handleSave}>Lưu biểu giá</Button>
          </>
        }
      >
        <form onSubmit={handleSave} className="space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <FormField label="Mã biểu giá" required error={errors.code}>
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
              <FormField label="Tên biểu giá" required error={errors.name}>
                <Input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} error={errors.name} />
              </FormField>
            </div>
            <FormField label="Thuế VAT (%)">
              <Input type="number" min="0" max="100" value={form.tax_rate} onChange={(e) => setForm({ ...form, tax_rate: e.target.value })} />
            </FormField>
            <FormField label="Phí BVMT (%)">
              <Input type="number" min="0" max="100" value={form.env_fee_rate} onChange={(e) => setForm({ ...form, env_fee_rate: e.target.value })} />
            </FormField>
          </div>

          <div className="pt-2">
            <div className="flex items-center justify-between mb-2">
              <span className="text-xs font-semibold text-[#172B3A]">Cấu hình các bậc tiêu thụ</span>
              <Button variant="outline" size="sm" onClick={addTier}>
                <Plus className="w-3.5 h-3.5" />
                Thêm bậc
              </Button>
            </div>
            {errors.tiers && <p className="text-xs text-[#DC2626] mb-2">{errors.tiers}</p>}
            <div className="space-y-2">
              {form.tiers.map((tier, idx) => (
                <div key={idx} className="grid grid-cols-12 gap-2 items-center bg-slate-50 p-2.5 rounded-lg border border-slate-200/70">
                  <div className="col-span-2 text-xs font-semibold text-[#172B3A]">Bậc {idx + 1}</div>
                  <div className="col-span-3">
                    <Input
                      type="number"
                      min="0"
                      placeholder="Từ (m³)"
                      value={tier.min_usage}
                      onChange={(e) => updateTier(idx, 'min_usage', e.target.value)}
                    />
                  </div>
                  <div className="col-span-3">
                    <Input
                      type="number"
                      min="0"
                      placeholder="Đến (trống = ∞)"
                      value={tier.max_usage ?? ''}
                      onChange={(e) => updateTier(idx, 'max_usage', e.target.value)}
                    />
                  </div>
                  <div className="col-span-3">
                    <Input
                      type="number"
                      min="0"
                      placeholder="Đơn giá"
                      value={tier.unit_price}
                      onChange={(e) => updateTier(idx, 'unit_price', e.target.value)}
                    />
                  </div>
                  <div className="col-span-1 flex justify-end">
                    <Button variant="ghost" size="icon" disabled={form.tiers.length <= 1} onClick={() => removeTier(idx)}>
                      <Trash2 className="w-4 h-4" />
                    </Button>
                  </div>
                </div>
              ))}
            </div>
          </div>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(confirmTarget)}
        onClose={() => setConfirmTarget(null)}
        onConfirm={handleDeactivate}
        title="Ngừng áp dụng biểu giá"
        message={`Ngừng áp dụng biểu giá "${confirmTarget?.name}"? Các hóa đơn cũ vẫn giữ nguyên giá trị đã tính.`}
        confirmText="Ngừng áp dụng"
      />
    </div>
  );
}
