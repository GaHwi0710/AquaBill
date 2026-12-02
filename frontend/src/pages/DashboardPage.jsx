import React, { useEffect, useState, useCallback } from 'react';
import { Link } from 'react-router-dom';
import {
  Users,
  Gauge,
  Banknote,
  Wallet,
  AlertTriangle,
  Clock,
  ArrowUpRight,
  Activity,
  ClipboardList,
  CreditCard,
  FileText,
} from 'lucide-react';
import {
  ResponsiveContainer,
  AreaChart,
  Area,
  BarChart,
  Bar,
  PieChart,
  Pie,
  Cell,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
} from 'recharts';
import { PageHeader } from '../components/shared/PageHeader';
import { StatCard } from '../components/shared/StatCard';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Card, CardHeader, CardContent } from '../components/ui/Card';
import { Button } from '../components/ui/Button';
import { LoadingState, ErrorState, EmptyState } from '../components/ui/StateViews';
import { reportApi } from '../services/api';
import { formatCurrency, formatVolume } from '../utils/format';

export function DashboardPage() {
  const [data, setData] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadDashboard = useCallback(() => {
    setLoading(true);
    setError('');
    reportApi
      .dashboard()
      .then((res) => setData(res.data))
      .catch((err) => setError(err.message || 'Không thể tải dữ liệu Dashboard'))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadDashboard();
  }, [loadDashboard]);

  if (loading) {
    return (
      <div>
        <PageHeader title="Tổng quan hệ thống" description="Đang tải số liệu vận hành từ máy chủ..." />
        <Card>
          <LoadingState rows={8} />
        </Card>
      </div>
    );
  }

  if (error || !data) {
    return (
      <div>
        <PageHeader title="Tổng quan hệ thống" description="Theo dõi chỉ số vận hành cấp nước, doanh thu và công nợ." />
        <Card>
          <ErrorState message={error} onRetry={loadDashboard} />
        </Card>
      </div>
    );
  }

  const paymentRatioData = [
    { name: 'Đã thanh toán', value: data.paidInvoices, color: '#16A34A' },
    { name: 'Thanh toán một phần', value: data.partialInvoices, color: '#0C4A6E' },
    { name: 'Chưa thu / Quá hạn', value: Math.max(0, data.unpaidInvoices - data.partialInvoices), color: '#D97706' },
  ];
  const paidPercent = Math.round((data.paidInvoices / Math.max(1, data.totalInvoices)) * 100);

  return (
    <div>
      <PageHeader
        title="Tổng quan hệ thống"
        description="Số liệu vận hành thực tế: khách hàng, đồng hồ nước, doanh thu, sản lượng và công nợ."
        breadcrumbs={[{ label: 'AquaBill' }, { label: 'Tổng quan' }]}
        actions={
          <div className="flex flex-wrap items-center gap-2">
            <Link to="/readings">
              <Button variant="outline" size="sm">
                <ClipboardList className="w-3.5 h-3.5" />
                Ghi chỉ số
              </Button>
            </Link>
            <Link to="/payments">
              <Button variant="outline" size="sm">
                <CreditCard className="w-3.5 h-3.5" />
                Thu tiền
              </Button>
            </Link>
            <Link to="/invoices">
              <Button size="sm">
                <FileText className="w-3.5 h-3.5" />
                Lập hóa đơn
                <ArrowUpRight className="w-3.5 h-3.5" />
              </Button>
            </Link>
          </div>
        }
      />

      {/* 6 KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-3 gap-4 mb-6">
        <StatCard
          title="Tổng số khách hàng"
          value={data.totalCustomers}
          subtitle="hồ sơ đang quản lý"
          icon={Users}
          tone="primary"
        />
        <StatCard
          title="Đồng hồ nước"
          value={`${data.activeMeters} / ${data.totalMeters}`}
          subtitle="đang hoạt động"
          icon={Gauge}
          tone="secondary"
        />
        <StatCard
          title="Tổng doanh thu hóa đơn"
          value={formatCurrency(data.totalRevenue)}
          subtitle={`Đã thu: ${formatCurrency(data.totalCollected)}`}
          icon={Banknote}
          tone="success"
        />
        <StatCard
          title="Tổng công nợ phải thu"
          value={formatCurrency(data.totalDebt)}
          subtitle={`Sản lượng: ${formatVolume(data.totalConsumption)}`}
          icon={Wallet}
          tone="danger"
        />
        <StatCard
          title="Hóa đơn chưa thanh toán"
          value={data.unpaidInvoices}
          subtitle={`Tỷ lệ thu đủ: ${paidPercent}%`}
          icon={Clock}
          tone="warning"
        />
        <StatCard
          title="Hóa đơn quá hạn"
          value={data.overdueInvoices}
          subtitle="cần đôn đốc thu hồi"
          icon={AlertTriangle}
          tone="danger"
        />
      </div>

      {/* Charts Row */}
      <div className="grid grid-cols-1 xl:grid-cols-3 gap-4 mb-6">
        <Card className="xl:col-span-2">
          <CardHeader title="Doanh thu & Thực thu theo kỳ" subtitle="Đối chiếu tổng hóa đơn và tiền đã thu (VNĐ)" />
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <AreaChart data={data.periodSeries} margin={{ top: 10, right: 12, left: 0, bottom: 0 }}>
                <defs>
                  <linearGradient id="revFill" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor="#0284C7" stopOpacity={0.16} />
                    <stop offset="95%" stopColor="#0284C7" stopOpacity={0} />
                  </linearGradient>
                </defs>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" vertical={false} />
                <XAxis dataKey="period" tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <YAxis
                  tickFormatter={(v) => `${(v / 1000000).toFixed(1)}tr`}
                  tick={{ fontSize: 12, fill: '#64748B' }}
                  axisLine={false}
                  tickLine={false}
                />
                <Tooltip formatter={(value, name) => [formatCurrency(value), name === 'revenue' ? 'Tổng hóa đơn' : 'Đã thu']} />
                <Area type="monotone" dataKey="revenue" stroke="#0284C7" strokeWidth={2.4} fill="url(#revFill)" />
                <Area type="monotone" dataKey="collected" stroke="#16A34A" strokeWidth={2} fill="none" />
              </AreaChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader title="Tỷ lệ thanh toán" subtitle="Phân bổ trạng thái hóa đơn" />
          <CardContent className="h-72 flex flex-col justify-between">
            <div className="h-44 relative">
              <ResponsiveContainer width="100%" height="100%">
                <PieChart>
                  <Pie
                    data={paymentRatioData}
                    dataKey="value"
                    nameKey="name"
                    cx="50%"
                    cy="50%"
                    innerRadius={52}
                    outerRadius={74}
                    paddingAngle={4}
                    cornerRadius={4}
                  >
                    {paymentRatioData.map((entry) => (
                      <Cell key={entry.name} fill={entry.color} />
                    ))}
                  </Pie>
                  <Tooltip />
                </PieChart>
              </ResponsiveContainer>
              <div className="absolute inset-0 flex flex-col items-center justify-center pointer-events-none">
                <span className="text-xl font-bold text-[#0F172A] tabular-nums">{paidPercent}%</span>
                <span className="text-[10px] text-[#64748B] font-medium">Đã thu đủ</span>
              </div>
            </div>
            <div className="space-y-2 pt-2 border-t border-slate-100">
              {paymentRatioData.map((item) => (
                <div key={item.name} className="flex items-center justify-between text-xs">
                  <div className="flex items-center gap-2 text-[#64748B]">
                    <span className="w-2.5 h-2.5 rounded-full" style={{ backgroundColor: item.color }} />
                    <span>{item.name}</span>
                  </div>
                  <span className="font-semibold text-[#0F172A] tabular-nums">{item.value} HĐ</span>
                </div>
              ))}
            </div>
          </CardContent>
        </Card>
      </div>

      {/* Customer Groups + Consumption + Pending Readings + Top Debtors */}
      <div className="grid grid-cols-1 xl:grid-cols-3 gap-4 mb-6">
        <Card>
          <CardHeader title="Lượng nước tiêu thụ theo kỳ (m³)" subtitle="Sản lượng nước phát sinh hóa đơn" />
          <CardContent className="h-64">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={data.periodSeries} margin={{ top: 10, right: 8, left: -12, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" vertical={false} />
                <XAxis dataKey="period" tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <YAxis tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <Tooltip formatter={(value) => [formatVolume(value), 'Tiêu thụ']} />
                <Bar dataKey="consumption" fill="#0C4A6E" radius={[6, 6, 0, 0]} maxBarSize={44} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader title="Cơ cấu nhóm khách hàng" subtitle="Sản lượng và doanh thu theo nhóm" />
          <CardContent className="h-64">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={data.customerGroups} layout="vertical" margin={{ top: 5, right: 16, left: 10, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" horizontal={false} />
                <XAxis type="number" tickFormatter={(v) => `${(v / 1000000).toFixed(1)}tr`} tick={{ fontSize: 11, fill: '#64748B' }} />
                <YAxis type="category" dataKey="group" width={115} tick={{ fontSize: 11, fill: '#0F172A' }} />
                <Tooltip formatter={(value) => [formatCurrency(value), 'Doanh thu']} />
                <Bar dataKey="revenue" fill="#0284C7" radius={[0, 6, 6, 0]} maxBarSize={22} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader
            title="Chỉ số chờ lập hóa đơn"
            subtitle="Các bản ghi đã chốt số nhưng chưa xuất HĐ"
            action={
              <Link to="/invoices" className="text-xs font-semibold text-[#0284C7] hover:underline">
                Lập HĐ
              </Link>
            }
          />
          {data.pendingReadings.length === 0 ? (
            <EmptyState title="Không còn chỉ số tồn" description="Tất cả chỉ số đã được xuất hóa đơn." />
          ) : (
            <div className="divide-y divide-slate-100">
              {data.pendingReadings.map((r) => (
                <div key={r.id} className="px-5 py-3 flex items-center justify-between text-xs">
                  <div>
                    <p className="font-semibold text-[#0F172A]">{r.customer_name}</p>
                    <p className="text-[#64748B] mt-0.5">{r.meter_code} • Kỳ {r.period}</p>
                  </div>
                  <span className="font-bold text-[#0284C7] tabular-nums">{formatVolume(r.consumption)}</span>
                </div>
              ))}
            </div>
          )}
        </Card>
      </div>

      {/* Recent Invoices + Top Debtors + Recent Activities */}
      <div className="grid grid-cols-1 xl:grid-cols-3 gap-4">
        <Card>
          <CardHeader
            title="Hóa đơn mới nhất"
            subtitle="Cập nhật gần đây"
            action={
              <Link to="/invoices" className="text-xs font-semibold text-[#0284C7] hover:underline">
                Xem tất cả
              </Link>
            }
          />
          <div className="divide-y divide-slate-100">
            {data.recentInvoices.map((inv) => (
              <div key={inv.id} className="px-5 py-3 flex items-center justify-between gap-3">
                <div className="min-w-0">
                  <p className="text-xs font-semibold text-[#0F172A] truncate">{inv.customer_name}</p>
                  <p className="text-[11px] text-[#64748B] mt-0.5 tabular-nums">
                    {inv.invoice_code} • {formatVolume(inv.consumption)}
                  </p>
                </div>
                <div className="text-right shrink-0">
                  <p className="text-xs font-semibold text-[#0F172A] tabular-nums">{formatCurrency(inv.total_amount)}</p>
                  <div className="mt-1">
                    <StatusBadge status={inv.status} />
                  </div>
                </div>
              </div>
            ))}
          </div>
        </Card>

        <Card>
          <CardHeader
            title="Khách hàng nợ cao"
            subtitle="Ưu tiên thu hồi công nợ"
            action={
              <Link to="/debts" className="text-xs font-semibold text-[#0284C7] hover:underline">
                Chi tiết nợ
              </Link>
            }
          />
          {data.topDebtors.length === 0 ? (
            <EmptyState title="Không có công nợ" description="Toàn bộ hóa đơn đã được thanh toán đủ." />
          ) : (
            <div className="divide-y divide-slate-100">
              {data.topDebtors.map((inv) => (
                <div key={inv.id} className="px-5 py-3 flex items-center justify-between gap-3">
                  <div className="min-w-0">
                    <p className="text-xs font-semibold text-[#0F172A] truncate">{inv.customer_name}</p>
                    <p className="text-[11px] text-[#64748B] mt-0.5">{inv.invoice_code} • Kỳ {inv.period}</p>
                  </div>
                  <div className="text-right shrink-0">
                    <p className="text-xs font-bold text-[#DC2626] tabular-nums">{formatCurrency(inv.remaining_amount)}</p>
                    <div className="mt-1">
                      <StatusBadge status={inv.status} />
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </Card>

        <Card>
          <CardHeader title="Hoạt động gần đây" subtitle="Nhật ký thao tác hệ thống" />
          <div className="divide-y divide-slate-100">
            {data.recentActivities.map((act) => (
              <div key={act.id} className="px-5 py-3 flex items-start gap-3">
                <div className="w-7 h-7 rounded-lg bg-[#0284C7]/10 text-[#0284C7] flex items-center justify-center shrink-0 mt-0.5">
                  <Activity className="w-3.5 h-3.5" />
                </div>
                <div className="min-w-0">
                  <p className="text-xs font-medium text-[#0F172A] leading-snug">{act.action}</p>
                  <p className="text-[11px] text-[#64748B] mt-0.5">
                    {act.actor} • {act.time}
                  </p>
                </div>
              </div>
            ))}
          </div>
        </Card>
      </div>
    </div>
  );
}
