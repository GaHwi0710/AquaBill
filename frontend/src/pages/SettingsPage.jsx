import React, { useState } from 'react';
import { Save } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { Card, CardHeader, CardContent } from '../components/ui/Card';
import { Button } from '../components/ui/Button';
import { FormField, Input } from '../components/ui/Input';
import { useToast } from '../context/ToastContext';

export function SettingsPage() {
  const { showToast } = useToast();
  const [settings, setSettings] = useState({
    companyName: 'Công ty Cấp nước Sạch AquaBill Hà Nội',
    taxCode: '0109876543',
    hotline: '1900 6868',
    address: 'Số 10 Nguyễn Văn Huyên, Cầu Giấy, Hà Nội',
    defaultVat: 5,
    defaultEnvFee: 10,
    dueDays: 15,
  });

  const handleSubmit = (e) => {
    e.preventDefault();
    showToast({ title: 'Lưu cài đặt thành công', message: 'Cấu hình hệ thống đã được cập nhật.' });
  };

  return (
    <div>
      <PageHeader
        title="Cài đặt hệ thống"
        description="Cấu hình thông tin đơn vị cung cấp nước, thuế suất mặc định và quy tắc kỳ hạn hóa đơn."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Cài đặt' }]}
      />

      <form onSubmit={handleSubmit} className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <Card>
          <CardHeader title="Thông tin đơn vị cấp nước" subtitle="Hiển thị trên hóa đơn và báo cáo" />
          <CardContent className="space-y-4">
            <FormField label="Tên đơn vị">
              <Input value={settings.companyName} onChange={(e) => setSettings({ ...settings, companyName: e.target.value })} />
            </FormField>
            <div className="grid grid-cols-2 gap-4">
              <FormField label="Mã số thuế">
                <Input value={settings.taxCode} onChange={(e) => setSettings({ ...settings, taxCode: e.target.value })} />
              </FormField>
              <FormField label="Tổng đài CSKH">
                <Input value={settings.hotline} onChange={(e) => setSettings({ ...settings, hotline: e.target.value })} />
              </FormField>
            </div>
            <FormField label="Địa chỉ trụ sở">
              <Input value={settings.address} onChange={(e) => setSettings({ ...settings, address: e.target.value })} />
            </FormField>
          </CardContent>
        </Card>

        <Card>
          <CardHeader title="Tham số tính tiền & Hóa đơn" subtitle="Áp dụng mặc định khi lập hóa đơn mới" />
          <CardContent className="space-y-4">
            <FormField label="Thuế VAT mặc định (%)">
              <Input type="number" min="0" max="100" value={settings.defaultVat} onChange={(e) => setSettings({ ...settings, defaultVat: e.target.value })} />
            </FormField>
            <FormField label="Phí bảo vệ môi trường mặc định (%)">
              <Input type="number" min="0" max="100" value={settings.defaultEnvFee} onChange={(e) => setSettings({ ...settings, defaultEnvFee: e.target.value })} />
            </FormField>
            <FormField label="Số ngày hạn thanh toán sau khi xuất hóa đơn">
              <Input type="number" min="1" value={settings.dueDays} onChange={(e) => setSettings({ ...settings, dueDays: e.target.value })} />
            </FormField>
            <div className="pt-2 flex justify-end">
              <Button type="submit">
                <Save className="w-4 h-4" />
                Lưu cấu hình
              </Button>
            </div>
          </CardContent>
        </Card>
      </form>
    </div>
  );
}
