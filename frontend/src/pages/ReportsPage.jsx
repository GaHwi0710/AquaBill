import React, { useState, useEffect, useCallback } from 'react';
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
import { Download, Banknote, Droplets, Wallet, FileText } from 'lucide-react';
import { PageHeader } from '../components/shared/PageHeader';
import { StatCard } from '../components/shared/StatCard';
import { Card, CardHeader, CardContent } from '../components/ui/Card';
import { Button } from '../components/ui/Button';
import { Select } from '../components/ui/Input';
import { LoadingState, ErrorState } from '../components/ui/StateViews';
import { CUSTOMER_TYPES } from '../data/mockData';
import { reportApi } from '../services/api';
import { formatCurrency, formatVolume, exportRowsToCsv } from '../utils/format';

export function ReportsPage() {
  const [periodFilter, setPeriodFilter] = useState('all');
  const [typeFilter, setTypeFilter] = useState('all');
  const [report, setReport] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadAnalytics = useCallback(() => {
    setLoading(true);
    setError('');
    reportApi
      .analytics({ period: periodFilter, customer_type_id: typeFilter })
      .then((res) => setReport(res.data))
      .catch((err) => setError(err.message))
      .finally(() => setLoading(false));
  }, [periodFilter, typeFilter]);

  useEffect(() => {
    loadAnalytics();
  }, [loadAnalytics]);

  const handleExport = () => {
    if (!report) return;
    exportRowsToCsv(
      'aquabill-bao-cao-nhom-khach-hang.csv',
      ['Nhóm khách hàng', 'Số khách hàng', 'Sản lượng (m3)', 'Doanh thu (VND)'],
      report.customerGroups.map((g) => [g.group, g.customers, g.volume, g.revenue])
    );
  };

  if (loading) {
    return (
      <div>
        <PageHeader title="Báo cáo & Thống kê" description="Đang tổng hợp số liệu từ máy chủ..." />
        <Card><LoadingState rows={7} /></Card>
      </div>
    );
  }

  if (error || !report) {
    return (
      <div>
        <PageHeader title="Báo cáo & Thống kê" description="Phân tích doanh thu, tiêu thụ và công nợ thực tế." />
        <Card><ErrorState message={error} onRetry={loadAnalytics} /></Card>
      </div>
    );
  }

  return (
    <div>
      <PageHeader
        title="Báo cáo & Thống kê"
        description="Phân tích doanh thu, thực thu, lượng nước tiêu thụ và công nợ từ dữ liệu Backend."
        breadcrumbs={[{ label: 'AquaBill', to: '/' }, { label: 'Báo cáo thống kê' }]}
        actions={
          <div className="flex flex-wrap items-center gap-2">
            <Select value={periodFilter} onChange={(e) => setPeriodFilter(e.target.value)} className="w-36">
              <option value="all">Tất cả kỳ</option>
              <option value="12/2026">Kỳ 12/2026</option>
              <option value="11/2026">Kỳ 11/2026</option>
            </Select>
            <Select value={typeFilter} onChange={(e) => setTypeFilter(e.target.value)} className="w-44">
              <option value="all">Tất cả nhóm KH</option>
              {CUSTOMER_TYPES.map((t) => (
                <option key={t.id} value={String(t.id)}>{t.name}</option>
              ))}
            </Select>
            <Button variant="outline" onClick={handleExport}>
              <Download className="w-4 h-4" />
              Xuất CSV
            </Button>
          </div>
        }
      />

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 mb-6">
        <StatCard title="Tổng giá trị hóa đơn" value={formatCurrency(report.summary.totalRevenue)} icon={Banknote} tone="primary" />
        <StatCard title="Tổng thực thu" value={formatCurrency(report.summary.totalCollected)} icon={FileText} tone="success" />
        <StatCard title="Công nợ còn lại" value={formatCurrency(report.summary.totalDebt)} icon={Wallet} tone="danger" />
        <StatCard title="Tổng lượng nước" value={formatVolume(report.summary.totalConsumption)} icon={Droplets} tone="secondary" />
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-4 mb-6">
        <Card>
          <CardHeader title="So sánh doanh thu & thực thu theo kỳ" subtitle="Đơn vị: VNĐ" />
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={report.periodSeries}>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" vertical={false} />
                <XAxis dataKey="period" tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <YAxis tickFormatter={(v) => `${(v / 1000000).toFixed(1)}tr`} tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <Tooltip formatter={(v, n) => [formatCurrency(v), n === 'revenue' ? 'Tổng hóa đơn' : 'Đã thu']} />
                <Bar dataKey="revenue" fill="#0284C7" radius={[6, 6, 0, 0]} maxBarSize={36} />
                <Bar dataKey="collected" fill="#16A34A" radius={[6, 6, 0, 0]} maxBarSize={36} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader title="Xu hướng lượng nước tiêu thụ" subtitle="Đơn vị: m³" />
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <LineChart data={report.periodSeries}>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" vertical={false} />
                <XAxis dataKey="period" tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <YAxis tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <Tooltip formatter={(v) => [formatVolume(v), 'Tiêu thụ']} />
                <Line type="monotone" dataKey="consumption" stroke="#0C4A6E" strokeWidth={2.5} dot={{ r: 4 }} />
              </LineChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>
      </div>

      <Card>
        <CardHeader title="Tổng hợp theo nhóm khách hàng" subtitle="Dữ liệu tổng hợp trực tiếp từ hóa đơn & khách hàng" />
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
            <tbody className="divide-y divide-slate-100 text-sm tabular-nums">
              {report.customerGroups.map((g) => (
                <tr key={g.group} className="hover:bg-slate-50/70">
                  <td className="px-5 py-3 font-medium text-[#0F172A]">{g.group}</td>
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
