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
  BarChart3,
  Receipt,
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
import { StatCard } from '../components/shared/StatCard';
import { StatusBadge } from '../components/shared/StatusBadge';
import { Card, CardHeader, CardContent } from '../components/ui/Card';
import { Button } from '../components/ui/Button';
import { Badge } from '../components/ui/Badge';
import { LoadingState, ErrorState, EmptyState } from '../components/ui/StateViews';
import { useAuth } from '../context/AuthContext';
import { reportApi, paymentApi } from '../services/api';
import { formatCurrency, formatVolume } from '../utils/format';

export function DashboardPage() {
  const { user } = useAuth();
  const [data, setData] = useState(null);
  const [transactions, setTransactions] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadDashboard = useCallback(() => {
    setLoading(true);
    setError('');
    Promise.all([reportApi.dashboard(), paymentApi.list()])
      .then(([dashRes, payRes]) => {
        setData(dashRes.data);
        setTransactions((payRes.data || []).slice(0, 5));
      })
      .catch((err) => setError(err.message || 'Không thể tải dữ liệu Dashboard'))
      .finally(() => setLoading(false));
  }, []);

  useEffect(() => {
    loadDashboard();
  }, [loadDashboard]);

  if (loading) {
    return (
      <div className="space-y-4">
        <div className="h-24 bg-white border border-[#E2E8F0] rounded-2xl animate-pulse" />
        <Card>
          <LoadingState rows={8} />
        </Card>
      </div>
    );
  }

  if (error || !data) {
    return (
      <Card>
        <ErrorState message={error} onRetry={loadDashboard} />
      </Card>
    );
  }

  const paymentRatioData = [
    { name: 'Đã thanh toán', value: data.paidInvoices, color: '#16A34A' },
    { name: 'Thanh toán một phần', value: data.partialInvoices, color: '#0C4A6E' },
    { name: 'Chưa thu / Quá hạn', value: Math.max(0, data.unpaidInvoices - data.partialInvoices), color: '#D97706' },
  ];
  const paidPercent = Math.round((data.paidInvoices / Math.max(1, data.totalInvoices)) * 100);
  const todayLabel = new Date().toLocaleDateString('vi-VN', {
    weekday: 'long',
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  });

  return (
    <div className="space-y-6">
      {/* Welcome & Quick Actions Section */}
      <Card className="p-5 sm:p-6 border-[#E2E8F0]">
        <div className="flex flex-col lg:flex-row lg:items-center lg:justify-between gap-4">
          <div className="space-y-1">
            <div className="flex flex-wrap items-center gap-2">
              <Badge tone="primary">{user?.roleLabel || 'Nhân sự AquaBill'}</Badge>
              <span className="text-xs text-[#64748B] capitalize">{todayLabel}</span>
            </div>
            <h1 className="text-xl sm:text-2xl font-bold text-[#0F172A] tracking-tight pt-1">
              Xin chào, {user?.fullName || 'bạn'}
            </h1>
            <p className="text-sm text-[#64748B]">
              Tổng quan vận hành hệ thống cấp nước, thu ngân và công nợ theo dữ liệu thực tế.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2 shrink-0">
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
            <Link to="/reports">
              <Button variant="outline" size="sm">
                <BarChart3 className="w-3.5 h-3.5" />
                Báo cáo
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
        </div>
      </Card>

      {/* Overview KPI Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-3 gap-4">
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
          subtitle="đang hoạt động bình thường"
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

      {/* Revenue Chart + Payment Statistics */}
      <div className="grid grid-cols-1 xl:grid-cols-3 gap-4">
        <Card className="xl:col-span-2">
          <CardHeader title="Doanh thu & Thực thu theo kỳ" subtitle="Đối chiếu tổng phát hành và tiền đã thu (VNĐ)" />
          <CardContent className="h-72">
            <ResponsiveContainer width="100%" height="100%">
              <AreaChart data={data.periodSeries} margin={{ top: 10, right: 12, left: 0, bottom: 0 }}>
                <defs>
                  <linearGradient id="revFill" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor="#0284C7" stopOpacity={0.14} />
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
                <Tooltip
                  formatter={(value, name) => [formatCurrency(value), name === 'revenue' ? 'Tổng hóa đơn' : 'Đã thu']}
                  contentStyle={{ borderRadius: 12, borderColor: '#E2E8F0', fontSize: 12 }}
                />
                <Area type="monotone" dataKey="revenue" stroke="#0284C7" strokeWidth={2.2} fill="url(#revFill)" />
                <Area type="monotone" dataKey="collected" stroke="#16A34A" strokeWidth={2} fill="none" />
              </AreaChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader title="Thống kê thanh toán" subtitle="Tỷ lệ hoàn tất thu tiền hóa đơn" />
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
                  <Tooltip contentStyle={{ borderRadius: 12, borderColor: '#E2E8F0', fontSize: 12 }} />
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

      {/* Water Consumption + Customer Breakdown + Pending Readings */}
      <div className="grid grid-cols-1 xl:grid-cols-3 gap-4">
        <Card>
          <CardHeader title="Lượng nước tiêu thụ (m³)" subtitle="Sản lượng cấp nước theo kỳ" />
          <CardContent className="h-64">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={data.periodSeries} margin={{ top: 10, right: 8, left: -12, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" vertical={false} />
                <XAxis dataKey="period" tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <YAxis tick={{ fontSize: 12, fill: '#64748B' }} axisLine={false} tickLine={false} />
                <Tooltip formatter={(value) => [formatVolume(value), 'Tiêu thụ']} contentStyle={{ borderRadius: 12, borderColor: '#E2E8F0', fontSize: 12 }} />
                <Bar dataKey="consumption" fill="#0C4A6E" radius={[6, 6, 0, 0]} maxBarSize={44} />
              </BarChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader title="Doanh thu theo nhóm khách hàng" subtitle="Phân bổ theo loại hình sử dụng" />
          <CardContent className="h-64">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={data.customerGroups} layout="vertical" margin={{ top: 5, right: 16, left: 10, bottom: 0 }}>
                <CartesianGrid strokeDasharray="3 3" stroke="#E2E8F0" horizontal={false} />
                <XAxis type="number" tickFormatter={(v) => `${(v / 1000000).toFixed(1)}tr`} tick={{ fontSize: 11, fill: '#64748B' }} />
                <YAxis type="category" dataKey="group" width={115} tick={{ fontSize: 11, fill: '#0F172A' }} />
                <Tooltip formatter={(value) => [formatCurrency(value), 'Doanh thu']} contentStyle={{ borderRadius: 12, borderColor: '#E2E8F0', fontSize: 12 }} />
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
                <div key={r.id} className="px-5 py-3 flex items-center justify-between text-xs hover:bg-[#F8FAFC] transition-colors">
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

      {/* Recent Transactions + Outstanding Debts + Recent Activities */}
      <div className="grid grid-cols-1 xl:grid-cols-3 gap-4">
        <Card>
          <CardHeader
            title="Giao dịch thanh toán gần đây"
            subtitle="Cập nhật thu tiền mới nhất"
            action={
              <Link to="/payments" className="text-xs font-semibold text-[#0284C7] hover:underline">
                Xem tất cả
              </Link>
            }
          />
          {transactions.length === 0 ? (
            <EmptyState title="Chưa có giao dịch" description="Chưa ghi nhận khoản thanh toán nào." />
          ) : (
            <div className="divide-y divide-slate-100">
              {transactions.map((tx) => (
                <div key={tx.id} className="px-5 py-3 flex items-center justify-between gap-3 hover:bg-[#F8FAFC] transition-colors">
                  <div className="flex items-center gap-2.5 min-w-0">
                    <div className="w-7 h-7 rounded-lg bg-[#16A34A]/10 text-[#16A34A] flex items-center justify-center shrink-0">
                      <Receipt className="w-3.5 h-3.5" />
                    </div>
                    <div className="min-w-0">
                      <p className="text-xs font-semibold text-[#0F172A] truncate">{tx.customer_name}</p>
                      <p className="text-[11px] text-[#64748B] mt-0.5 tabular-nums">{tx.transaction_code} • {tx.invoice_code}</p>
                    </div>
                  </div>
                  <div className="text-right shrink-0">
                    <p className="text-xs font-bold text-[#16A34A] tabular-nums">+{formatCurrency(tx.amount)}</p>
                    <div className="mt-1"><StatusBadge status={tx.method} /></div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </Card>

        <Card>
          <CardHeader
            title="Công nợ chưa thanh toán"
            subtitle="Khách hàng có dư nợ cao nhất"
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
                <div key={inv.id} className="px-5 py-3 flex items-center justify-between gap-3 hover:bg-[#F8FAFC] transition-colors">
                  <div className="min-w-0">
                    <p className="text-xs font-semibold text-[#0F172A] truncate">{inv.customer_name}</p>
                    <p className="text-[11px] text-[#64748B] mt-0.5 tabular-nums">{inv.invoice_code} • Kỳ {inv.period}</p>
                  </div>
                  <div className="text-right shrink-0">
                    <p className="text-xs font-bold text-[#DC2626] tabular-nums">{formatCurrency(inv.remaining_amount)}</p>
                    <div className="mt-1"><StatusBadge status={inv.status} /></div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </Card>

        <Card>
          <CardHeader title="Hoạt động gần đây" subtitle="Nhật ký thao tác nghiệp vụ" />
          <div className="divide-y divide-slate-100">
            {data.recentActivities.map((act) => (
              <div key={act.id} className="px-5 py-3 flex items-start gap-3 hover:bg-[#F8FAFC] transition-colors">
                <div className="w-7 h-7 rounded-lg bg-[#0284C7]/10 text-[#0284C7] flex items-center justify-center shrink-0 mt-0.5">
                  <Activity className="w-3.5 h-3.5" />
                </div>
                <div className="min-w-0">
                  <p className="text-xs font-medium text-[#0F172A] leading-snug">{act.action}</p>
                  <p className="text-[11px] text-[#64748B] mt-0.5">{act.actor} • {act.time}</p>
                </div>
              </div>
            ))}
          </div>
        </Card>
      </div>
    </div>
  );
}
