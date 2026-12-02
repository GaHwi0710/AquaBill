import React, { useState, useEffect, useCallback } from 'react';
import { Save } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { Card, CardHeader, CardContent } from '../components/ui/Card';
import { Button } from '../components/ui/Button';
import { FormField, Input } from '../components/ui/Input';
import { LoadingState, ErrorState } from '../components/ui/StateViews';
import { useToast } from '../context/ToastContext';
import { settingsApi } from '../services/api';

export function SettingsPage() {
  const { showToast } = useToast();
  const [settings, setSettings] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  const loadSettings = useCallback(() => {
    setLoading(true);
    setError('');
    settingsApi
      .get()
      .then((res) => setSettings(res.data))
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadSettings();
  }, [loadSettings]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      const res = await settingsApi.update(settings);
      setSettings(res.data);
      showToast({ title: 'Lưu cài đặt thành công', message: 'Cấu hình dùng chung đã được lưu trên Backend.' });
    } catch (err) {
      showToast({ title: 'Không thể lưu cài đặt', message: err.message, type: 'error' });
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <div>
        <PageHeader title="Cài đặt hệ thống" description="Đang tải cấu hình..." />
        <Card><LoadingState rows={5} /></Card>
      </div>
    );
  }

  if (error || !settings) {
    return (
      <div>
        <PageHeader title="Cài đặt hệ thống" description="Cấu hình thông tin đơn vị và tham số hóa đơn." />
        <Card><ErrorState message={error} onRetry={loadSettings} /></Card>
      </div>
    );
  }

  return (
    <div>
      <PageHeader
        title="Cài đặt hệ thống"
        description="Cấu hình dùng chung của đơn vị cấp nước, thuế suất mặc định và ngưỡng cảnh báo bất thường."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Cài đặt' }]}
      />

      <form onSubmit={handleSubmit} className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <Card>
          <CardHeader title="Thông tin đơn vị cấp nước" subtitle="Hiển thị trên hóa đơn và biên nhận thanh toán" />
          <CardContent className="space-y-4">
            <FormField label="Tên đơn vị">
              <Input value={settings.companyName || ''} onChange={(e) => setSettings({ ...settings, companyName: e.target.value })} />
            </FormField>
            <div className="grid grid-cols-2 gap-4">
              <FormField label="Mã số thuế">
                <Input value={settings.taxCode || ''} onChange={(e) => setSettings({ ...settings, taxCode: e.target.value })} />
              </FormField>
              <FormField label="Tổng đài CSKH">
                <Input value={settings.hotline || ''} onChange={(e) => setSettings({ ...settings, hotline: e.target.value })} />
              </FormField>
            </div>
            <FormField label="Địa chỉ trụ sở">
              <Input value={settings.address || ''} onChange={(e) => setSettings({ ...settings, address: e.target.value })} />
            </FormField>
          </CardContent>
        </Card>

        <Card>
          <CardHeader title="Tham số tính tiền & Cảnh báo" subtitle="Chỉ Quản trị viên (Admin) được phép cập nhật" />
          <CardContent className="space-y-4">
            <div className="grid grid-cols-2 gap-4">
              <FormField label="Thuế VAT mặc định (%)">
                <Input type="number" min="0" max="100" value={settings.defaultVat ?? 5} onChange={(e) => setSettings({ ...settings, defaultVat: Number(e.target.value) })} />
              </FormField>
              <FormField label="Phí BVMT mặc định (%)">
                <Input type="number" min="0" max="100" value={settings.defaultEnvFee ?? 10} onChange={(e) => setSettings({ ...settings, defaultEnvFee: Number(e.target.value) })} />
              </FormField>
            </div>
            <div className="grid grid-cols-2 gap-4">
              <FormField label="Hạn thanh toán (ngày)">
                <Input type="number" min="1" value={settings.dueDays ?? 15} onChange={(e) => setSettings({ ...settings, dueDays: Number(e.target.value) })} />
              </FormField>
              <FormField label="Hệ số cảnh báo tiêu thụ (lần TB)">
                <Input type="number" step="0.1" min="1" value={settings.anomalyThresholdMultiplier ?? 2.5} onChange={(e) => setSettings({ ...settings, anomalyThresholdMultiplier: Number(e.target.value) })} />
              </FormField>
            </div>
            <div className="pt-2 flex justify-end">
              <Button type="submit" disabled={saving}>
                <Save className="w-4 h-4" />
                {saving ? 'Đang lưu...' : 'Lưu cấu hình'}
              </Button>
            </div>
          </CardContent>
        </Card>
      </form>
    </div>
  );
}
