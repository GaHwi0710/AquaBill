import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Users,
  Gauge,
  Banknote,
  Droplets,
  CheckCircle2,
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
import {
  INITIAL_CUSTOMERS,
  INITIAL_METERS,
  INITIAL_INVOICES,
  MONTHLY_STATS,
  RECENT_ACTIVITIES,
} from '../data/mockData';
import { reportApi } from '../services/api';
import { formatCurrency, formatVolume } from '../utils/format';

export function DashboardPage() {
  const [summary, setSummary] = useState(null);

  useEffect(() => {
    reportApi
      .dashboard()
      .then((res) => {
        if (res?.data) setSummary(res.data);
      })
      .catch(() => {});
  }, []);

  const totalCustomers = summary?.totalCustomers ?? INITIAL_CUSTOMERS.length;
  const totalMeters = summary?.totalMeters ?? INITIAL_METERS.length;
  const activeMeters = summary?.activeMeters ?? INITIAL_METERS.filter((m) => m.status === 'active').length;
  const monthRevenue = MONTHLY_STATS[MONTHLY_STATS.length - 1].revenue;
  const monthConsumption = MONTHLY_STATS[MONTHLY_STATS.length - 1].consumption;
  const paidInvoices = summary?.paidInvoices ?? INITIAL_INVOICES.filter((i) => i.status === 'paid').length;
  const partialInvoices = summary?.partialInvoices ?? INITIAL_INVOICES.filter((i) => i.status === 'partial').length;
  const unpaidInvoices =
    summary?.unpaidInvoices ?? INITIAL_INVOICES.filter((i) => ['unpaid', 'overdue'].includes(i.status)).length;
  const totalInvoices = summary?.totalInvoices ?? INITIAL_INVOICES.length;
  const recentInvoices = summary?.recentInvoices ?? INITIAL_INVOICES.slice(0, 5);

  const paymentRatioData = [
    { name: 'Đã thanh toán', value: paidInvoices, color: '#16A34A' },
    { name: 'Thanh toán một phần', value: partialInvoices, color: '#0C4A6E' },
    { name: 'Chưa thanh toán / Quá hạn', value: unpaidInvoices, color: '#D97706' },
  ];

  const paidPercent = Math.round((paidInvoices / Math.max(1, totalInvoices)) * 100);

  return (
    <div>
      <PageHeader
        title="Tổng quan hệ thống"
        description="Theo dõi chỉ số vận hành cấp nước, doanh thu kỳ hiện tại và tình hình thanh toán."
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

      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-3 gap-4 mb-6">
        <StatCard
          title="Tổng số khách hàng"
          value={totalCustomers}
          trend="+4,2%"
          subtitle="so với tháng trước"
          icon={Users}
          tone="primary"
        />
        <StatCard
          title="Đồng hồ đang hoạt động"
          value={`${activeMeters} / ${totalMeters}`}
          subtitle="1 đồng hồ chờ thay thế"
          icon={Gauge}
          tone="secondary"
        />
        <StatCard
          title="Tổng doanh thu tháng 12"
          value={formatCurrency(monthRevenue)}
          trend="+6,6%"
          subtitle="so với T11/2026"
          icon={Banknote}
          tone="success"
        />
        <StatCard
          title="Tổng lượng nước tiêu thụ"
          value={formatVolume(monthConsumption)}
          trend="+5,3%"
          subtitle="sản lượng ghi nhận kỳ 12"
          icon={Droplets}
          tone="primary"
        />
        <StatCard
          title="Hóa đơn đã thanh toán"
          value={paidInvoices}
          subtitle={`Chiếm ${paidPercent}% tổng hóa đơn`}
          icon={CheckCircle2}
          tone="success"
        />
        <StatCard
          title="Hóa đơn chưa thanh toán"
          value={partialInvoices + unpaidInvoices}
          subtitle="Gồm chưa thu, một phần & quá hạn"
          icon={Clock}
          tone="warning"
        />
      </div>

      <div className="grid grid-cols-1 xl:grid-cols-3 gap-4 mb-6">
        <Card className="xl:col-span-2">
          <CardHeader
            title="Doanh thu theo tháng"
            subtitle="Biến động doanh thu tiền nước 6 tháng gần nhất (VNĐ)"
            action={
              <span className="text-[11px] font-semibold text-[#0284C7] bg-[#0284C7]/10 px-2.5 py-1 rounded-full">
                Kỳ 07 – 12/2026
              </span>
            }
          />
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <AreaChart data={MONTHLY_STATS} margin={{ top: 10, right: 12, left: 0, bottom: 0 }}>
                <defs>
                  <linearGradient id="revFill" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor="#0284C7" stopOpacity={0.14} />
                    <stop offset="95%" stopColor="#0284C7" stopOpacity={0} />
                  </linearGradient>
                </defs>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" vertical={false} />
                <XAxis dataKey="month" tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <YAxis
                  tickFormatter={(v) => `${(v / 1000000).toFixed(0)}tr`}
                  tick={{ fontSize: 12, fill: '#64748B' }}
                  axisLine={false}
                  tickLine={false}
                />
                <Tooltip
                  formatter={(value) => [formatCurrency(value), 'Doanh thu']}
                  contentStyle={{
                    borderRadius: 12,
                    borderColor: '#E2E8F0',
                    boxShadow: '0 4px 12px rgba(15,23,42,0.06)',
                    fontSize: 12,
                  }}
                />
                <Area type="monotone" dataKey="revenue" stroke="#0284C7" strokeWidth={2.4} fill="url(#revFill)" />
              </AreaChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader title="Tỷ lệ thanh toán" subtitle="Phân bổ trạng thái hóa đơn kỳ hiện tại" />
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
                  <Tooltip
                    contentStyle={{
                      borderRadius: 12,
                      borderColor: '#E2E8F0',
                      boxShadow: '0 4px 12px rgba(15,23,42,0.06)',
                      fontSize: 12,
                    }}
                  />
                </PieChart>
              </ResponsiveContainer>
              <div className="absolute inset-0 flex flex-col items-center justify-center pointer-events-none">
                <span className="text-xl font-bold text-[#172B3A] tabular-nums">{paidPercent}%</span>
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
                  <span className="font-semibold text-[#172B3A] tabular-nums">{item.value} HĐ</span>
                </div>
              ))}
            </div>
          </CardContent>
        </Card>
      </div>

      <div className="grid grid-cols-1 xl:grid-cols-3 gap-4">
        <Card>
          <CardHeader title="Lượng nước tiêu thụ (m³)" subtitle="Sản lượng cấp nước qua các kỳ" />
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={MONTHLY_STATS} margin={{ top: 10, right: 8, left: -12, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" vertical={false} />
                <XAxis dataKey="month" tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <YAxis tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <Tooltip
                  formatter={(value) => [formatVolume(value), 'Tiêu thụ']}
                  contentStyle={{
                    borderRadius: 12,
                    borderColor: '#E2E8F0',
                    boxShadow: '0 4px 12px rgba(15,23,42,0.06)',
                    fontSize: 12,
                  }}
                />
                <Bar dataKey="consumption" fill="#0C4A6E" radius={[6, 6, 0, 0]} maxBarSize={36} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card className="xl:col-span-1">
          <CardHeader
            title="Hóa đơn gần đây"
            subtitle="Cập nhật mới nhất trong kỳ"
            action={
              <Link to="/invoices" className="text-xs font-semibold text-[#0284C7] hover:underline">
                Xem tất cả
              </Link>
            }
          />
          <div className="divide-y divide-slate-100">
            {recentInvoices.map((inv) => (
              <div key={inv.id} className="px-5 py-3 flex items-center justify-between gap-3 hover:bg-slate-50/70 transition-colors">
                <div className="min-w-0">
                  <p className="text-xs font-semibold text-[#172B3A] truncate">{inv.customer_name}</p>
                  <p className="text-[11px] text-[#64748B] mt-0.5 tabular-nums">
                    {inv.invoice_code} • {formatVolume(inv.consumption)}
                  </p>
                </div>
                <div className="text-right shrink-0">
                  <p className="text-xs font-semibold text-[#172B3A] tabular-nums">{formatCurrency(inv.total_amount)}</p>
                  <div className="mt-1">
                    <StatusBadge status={inv.status} />
                  </div>
                </div>
              </div>
            ))}
          </div>
        </Card>

        <Card>
          <CardHeader title="Hoạt động gần đây" subtitle="Nhật ký thao tác nghiệp vụ" />
          <div className="divide-y divide-slate-100">
            {RECENT_ACTIVITIES.map((act) => (
              <div key={act.id} className="px-5 py-3 flex items-start gap-3 hover:bg-slate-50/70 transition-colors">
                <div className="w-7 h-7 rounded-lg bg-[#0284C7]/10 text-[#0284C7] flex items-center justify-center shrink-0 mt-0.5">
                  <Activity className="w-3.5 h-3.5" />
                </div>
                <div className="min-w-0">
                  <p className="text-xs font-medium text-[#172B3A] leading-snug">{act.action}</p>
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
