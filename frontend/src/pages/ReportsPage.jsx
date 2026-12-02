import React, { useState } from 'react';
import {
  ResponsiveContainer,
  BarChart,
  Bar,
  LineChart,
  Line,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
} from 'recharts';
import { Download } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { Card, CardHeader, CardContent } from '../components/ui/Card';
import { Button } from '../components/ui/Button';
import { Select } from '../components/ui/Input';
import { MONTHLY_STATS, INITIAL_CUSTOMERS } from '../data/mockData';
import { useToast } from '../context/ToastContext';
import { formatCurrency, formatVolume } from '../utils/format';

const GROUP_SUMMARY = [
  { group: 'Hộ sinh hoạt', customers: INITIAL_CUSTOMERS.filter((c) => c.customer_type_id === 1).length, volume: 1920, revenue: 13250000 },
  { group: 'Kinh doanh dịch vụ', customers: INITIAL_CUSTOMERS.filter((c) => c.customer_type_id === 2).length, volume: 1640, revenue: 24100000 },
  { group: 'Sản xuất công nghiệp', customers: INITIAL_CUSTOMERS.filter((c) => c.customer_type_id === 3).length, volume: 1120, revenue: 12850000 },
  { group: 'Cơ quan hành chính', customers: INITIAL_CUSTOMERS.filter((c) => c.customer_type_id === 4).length, volume: 500, revenue: 4400000 },
];

export function ReportsPage() {
  const { showToast } = useToast();
  const [range, setRange] = useState('6m');

  const chartData = range === '3m' ? MONTHLY_STATS.slice(-3) : MONTHLY_STATS;

  const handleExport = () => {
    showToast({
      title: 'Xuất báo cáo',
      message: 'Báo cáo thống kê doanh thu & sản lượng đã sẵn sàng tải xuống.',
      type: 'info',
    });
  };

  return (
    <div>
      <PageHeader
        title="Báo cáo & Thống kê"
        description="Phân tích doanh thu, lượng nước tiêu thụ theo kỳ và cơ cấu theo nhóm khách hàng."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Báo cáo thống kê' }]}
        actions={
          <div className="flex items-center gap-2">
            <Select value={range} onChange={(e) => setRange(e.target.value)} className="w-40">
              <option value="6m">6 tháng gần nhất</option>
              <option value="3m">3 tháng gần nhất</option>
            </Select>
            <Button variant="outline" onClick={handleExport}>
              <Download className="w-4 h-4" />
              Xuất báo cáo
            </Button>
          </div>
        }
      />

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-4 mb-6">
        <Card>
          <CardHeader title="Thống kê doanh thu theo tháng" subtitle="Đơn vị: VNĐ" />
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={chartData}>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" vertical={false} />
                <XAxis dataKey="month" tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <YAxis
                  tickFormatter={(v) => `${(v / 1000000).toFixed(0)}tr`}
                  tick={{ fontSize: 12, fill: '#64748B' }}
                  axisLine={false}
                  tickLine={false}
                />
                <Tooltip formatter={(v) => [formatCurrency(v), 'Doanh thu']} />
                <Bar dataKey="revenue" fill="#0284C7" radius={[6, 6, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader title="Xu hướng lượng nước tiêu thụ" subtitle="Đơn vị: m³" />
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <LineChart data={chartData}>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" vertical={false} />
                <XAxis dataKey="month" tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <YAxis tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <Tooltip formatter={(v) => [formatVolume(v), 'Tiêu thụ']} />
                <Line type="monotone" dataKey="consumption" stroke="#0C4A6E" strokeWidth={2.5} dot={{ r: 4 }} />
              </LineChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
      </div>

      <Card>
        <CardHeader title="Tổng hợp theo nhóm khách hàng (Kỳ 12/2026)" subtitle="Phân bổ sản lượng và doanh thu" />
        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="bg-slate-50 border-b border-slate-200 text-[11px] font-semibold uppercase tracking-wider text-[#64748B]">
                <th className="px-5 py-3">Nhóm khách hàng</th>
                <th className="px-5 py-3 text-right">Số khách hàng</th>
                <th className="px-5 py-3 text-right">Sản lượng (m³)</th>
                <th className="px-5 py-3 text-right">Doanh thu</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100 text-sm">
              {GROUP_SUMMARY.map((g) => (
                <tr key={g.group} className="hover:bg-slate-50/70">
                  <td className="px-5 py-3 font-medium text-[#172B3A]">{g.group}</td>
                  <td className="px-5 py-3 text-right">{g.customers}</td>
                  <td className="px-5 py-3 text-right">{formatVolume(g.volume)}</td>
                  <td className="px-5 py-3 text-right font-semibold text-[#0284C7]">{formatCurrency(g.revenue)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Card>
    </div>
  );
}
