import React, { useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  Droplets,
  LayoutDashboard,
  Users,
  Gauge,
  ClipboardList,
  Tags,
  FileText,
  CreditCard,
  AlertCircle,
  BarChart3,
  UserCog,
  Settings,
  Search,
  Bell,
  LogOut,
  Menu,
  X,
  ChevronRight,
  CalendarClock,
  PanelLeftClose,
  PanelLeftOpen,
} from 'lucide-react';
import { useAuth } from '../context/AuthContext';

const NAV_GROUPS = [
  {
    title: 'Tổng quan',
    items: [{ label: 'Tổng quan', to: '/', icon: LayoutDashboard }],
  },
  {
    title: 'Quản lý vận hành',
    items: [
      { label: 'Khách hàng', to: '/customers', icon: Users },
      { label: 'Đồng hồ nước', to: '/meters', icon: Gauge },
      { label: 'Ghi chỉ số', to: '/readings', icon: ClipboardList },
    ],
  },
  {
    title: 'Tài chính & Hóa đơn',
    items: [
      { label: 'Biểu giá nước', to: '/tariffs', icon: Tags },
      { label: 'Hóa đơn', to: '/invoices', icon: FileText },
      { label: 'Thanh toán', to: '/payments', icon: CreditCard },
      { label: 'Công nợ', to: '/debts', icon: AlertCircle },
      { label: 'Báo cáo thống kê', to: '/reports', icon: BarChart3 },
    ],
  },
  {
    title: 'Hệ thống',
    items: [
      { label: 'Quản lý tài khoản', to: '/users', icon: UserCog },
      { label: 'Cài đặt', to: '/settings', icon: Settings },
    ],
  },
];

const ROUTE_TITLES = {
  '/': 'Tổng quan',
  '/customers': 'Khách hàng',
  '/meters': 'Đồng hồ nước',
  '/readings': 'Ghi chỉ số',
  '/tariffs': 'Biểu giá nước',
  '/invoices': 'Hóa đơn',
  '/payments': 'Thanh toán',
  '/debts': 'Công nợ',
  '/reports': 'Báo cáo thống kê',
  '/users': 'Quản lý tài khoản',
  '/settings': 'Cài đặt',
};

export function DashboardLayout() {
  const { user, logout } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [mobileOpen, setMobileOpen] = useState(false);
  const [collapsed, setCollapsed] = useState(false);
  const [notifOpen, setNotifOpen] = useState(false);
  const [profileOpen, setProfileOpen] = useState(false);
  const [globalSearch, setGlobalSearch] = useState('');

  const currentLabel = ROUTE_TITLES[location.pathname] || 'Tổng quan';

  const handleGlobalSearchSubmit = (e) => {
    e.preventDefault();
    if (!globalSearch.trim()) return;
    navigate(`/customers?q=${encodeURIComponent(globalSearch.trim())}`);
    setGlobalSearch('');
  };

  const renderSidebar = (isMobile = false) => {
    const compact = !isMobile && collapsed;
    return (
      <div className="flex flex-col h-full bg-white border-r border-slate-200/90">
        <div className={`h-16 border-b border-slate-100 flex items-center shrink-0 ${compact ? 'justify-center px-2' : 'justify-between px-4'}`}>
          <div className="flex items-center gap-2.5 min-w-0">
            <div className="w-9 h-9 rounded-xl bg-[#0284C7] text-white flex items-center justify-center shadow-[0_2px_6px_rgba(2,132,199,0.28)] shrink-0">
              <Droplets className="w-5 h-5" />
            </div>
            {!compact && (
              <div className="min-w-0">
                <span className="text-[15px] font-bold text-[#0F172A] tracking-tight block leading-none">
                  AquaBill
                </span>
                <span className="text-[11px] text-[#64748B] font-medium mt-0.5 block truncate">Water Utility ERP</span>
              </div>
            )}
          </div>
          {isMobile ? (
            <button
              type="button"
              className="p-1.5 rounded-lg text-slate-500 hover:bg-slate-100"
              onClick={() => setMobileOpen(false)}
              aria-label="Đóng menu"
            >
              <X className="w-5 h-5" />
            </button>
          ) : (
            !compact && (
              <button
                type="button"
                onClick={() => setCollapsed(true)}
                className="p-1.5 rounded-lg text-slate-400 hover:text-[#0F172A] hover:bg-slate-100 transition-colors"
                title="Thu gọn thanh bên"
                aria-label="Thu gọn thanh bên"
              >
                <PanelLeftClose className="w-4 h-4" />
              </button>
            )
          )}
        </div>

        {compact && (
          <div className="flex justify-center py-2 border-b border-slate-100">
            <button
              type="button"
              onClick={() => setCollapsed(false)}
              className="p-1.5 rounded-lg text-slate-400 hover:text-[#0F172A] hover:bg-slate-100"
              title="Mở rộng thanh bên"
              aria-label="Mở rộng thanh bên"
            >
              <PanelLeftOpen className="w-4 h-4" />
            </button>
          </div>
        )}

        <nav className="flex-1 overflow-y-auto px-2.5 py-4 space-y-5" aria-label="Điều hướng chính">
          {NAV_GROUPS.map((group) => (
            <div key={group.title}>
              {!compact && (
                <p className="px-3 mb-1.5 text-[10px] font-semibold uppercase tracking-wider text-slate-400">
                  {group.title}
                </p>
              )}
              <div className="space-y-0.5">
                {group.items.map((item) => {
                  const Icon = item.icon;
                  return (
                    <NavLink
                      key={item.to}
                      to={item.to}
                      end={item.to === '/'}
                      title={compact ? item.label : undefined}
                      onClick={() => setMobileOpen(false)}
                      className={({ isActive }) =>
                        `group relative flex items-center ${compact ? 'justify-center px-2' : 'gap-3 px-3'} py-2 rounded-xl text-[13px] font-medium transition-all ${
                          isActive
                            ? 'bg-[#0284C7]/[0.08] text-[#0284C7] font-semibold'
                            : 'text-[#64748B] hover:bg-slate-100/70 hover:text-[#0F172A]'
                        }`
                      }
                    >
                      {({ isActive }) => (
                        <>
                          {isActive && (
                            <span className="absolute left-0 top-1/2 -translate-y-1/2 w-1 h-5 rounded-r-full bg-[#0284C7]" />
                          )}
                          <Icon className={`w-4 h-4 shrink-0 ${isActive ? 'text-[#0284C7]' : 'text-slate-400 group-hover:text-[#0F172A]'}`} />
                          {!compact && <span className="truncate">{item.label}</span>}
                        </>
                      )}
                    </NavLink>
                  );
                })}
              </div>
            </div>
          ))}
        </nav>

        <div className="p-2.5 border-t border-slate-100 space-y-2">
          {!compact && (
            <div className="px-3 py-2.5 rounded-xl bg-[#F8FAFC] border border-slate-200/80 flex items-center gap-2.5">
              <div className="w-7 h-7 rounded-lg bg-[#0284C7]/10 text-[#0284C7] flex items-center justify-center shrink-0">
                <CalendarClock className="w-3.5 h-3.5" />
              </div>
              <div className="min-w-0">
                <p className="text-[11px] font-semibold text-[#0F172A] truncate">Kỳ 12/2026</p>
                <p className="text-[10px] text-[#16A34A] font-medium">Đang mở ghi chỉ số</p>
              </div>
            </div>
          )}

          <button
            type="button"
            onClick={logout}
            title={compact ? 'Đăng xuất' : undefined}
            className={`w-full flex items-center ${compact ? 'justify-center px-2' : 'gap-3 px-3'} py-2 rounded-xl text-[13px] font-medium text-[#64748B] hover:bg-red-50 hover:text-[#DC2626] transition-colors`}
          >
            <LogOut className="w-4 h-4 shrink-0" />
            {!compact && <span>Đăng xuất</span>}
          </button>
        </div>
      </div>
    );
  };

  return (
    <div className="min-h-screen bg-[#F8FAFC] flex">
      {/* Desktop Collapsible Sidebar */}
      <aside className={`hidden lg:block fixed inset-y-0 left-0 z-30 transition-all duration-200 ${collapsed ? 'w-20' : 'w-64'}`}>
        {renderSidebar(false)}
      </aside>

      {/* Mobile Drawer */}
      {mobileOpen && (
        <div className="fixed inset-0 z-40 lg:hidden flex">
          <div className="fixed inset-0 bg-slate-900/40" onClick={() => setMobileOpen(false)} />
          <aside className="relative w-64 max-w-[80vw] h-full z-50">{renderSidebar(true)}</aside>
        </div>
      )}

      {/* Main Content */}
      <div className={`flex-1 flex flex-col min-w-0 transition-all duration-200 ${collapsed ? 'lg:pl-20' : 'lg:pl-64'}`}>
        <header className="h-16 bg-white/95 backdrop-blur-sm border-b border-slate-200/90 px-4 sm:px-6 flex items-center justify-between gap-4 sticky top-0 z-20 print:hidden">
          <div className="flex items-center gap-3 min-w-0">
            <button
              type="button"
              onClick={() => setMobileOpen(true)}
              className="lg:hidden p-2 rounded-lg text-[#64748B] hover:bg-slate-100"
              aria-label="Mở menu"
            >
              <Menu className="w-5 h-5" />
            </button>
            <div className="hidden sm:flex items-center gap-1.5 text-xs text-[#64748B]">
              <span>AquaBill</span>
              <ChevronRight className="w-3.5 h-3.5 text-slate-400" />
              <span className="font-semibold text-[#0F172A]">{currentLabel}</span>
            </div>
          </div>

          <div className="flex items-center gap-3">
            <form onSubmit={handleGlobalSearchSubmit} className="hidden md:block relative w-72">
              <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
              <input
                type="text"
                value={globalSearch}
                onChange={(e) => setGlobalSearch(e.target.value)}
                placeholder="Tìm nhanh khách hàng, mã KH..."
                aria-label="Tìm nhanh khách hàng"
                className="w-full h-9 pl-9 pr-14 text-xs bg-[#F8FAFC] border border-slate-200 rounded-xl text-[#0F172A] placeholder:text-slate-400 focus:outline-none focus:bg-white focus:border-[#0284C7] transition-colors"
              />
              <span className="absolute right-2.5 top-1/2 -translate-y-1/2 px-1.5 py-0.5 text-[10px] font-medium text-slate-400 bg-white border border-slate-200 rounded">
                Enter
              </span>
            </form>

            {/* Notifications */}
            <div className="relative">
              <button
                type="button"
                onClick={() => {
                  setNotifOpen((prev) => !prev);
                  setProfileOpen(false);
                }}
                className="relative p-2 rounded-xl border border-transparent hover:border-slate-200 text-[#64748B] hover:bg-slate-50 hover:text-[#0F172A] transition-colors"
                aria-label="Thông báo"
              >
                <Bell className="w-4 h-4" />
                <span className="absolute top-2 right-2 w-2 h-2 rounded-full bg-[#DC2626] ring-2 ring-white" />
              </button>

              {notifOpen && (
                <div className="absolute right-0 mt-2 w-80 bg-white border border-slate-200 rounded-2xl shadow-lg py-2 z-30">
                  <div className="px-4 py-2 border-b border-slate-100 flex items-center justify-between">
                    <span className="text-xs font-semibold text-[#0F172A]">Thông báo hệ thống</span>
                    <span className="text-[11px] text-[#0284C7] font-semibold bg-[#0284C7]/10 px-2 py-0.5 rounded-full">
                      Cảnh báo kỳ
                    </span>
                  </div>
                  <div className="divide-y divide-slate-100 text-xs">
                    <div className="px-4 py-2.5 hover:bg-slate-50">
                      <p className="font-medium text-[#0F172A]">Kiểm tra hóa đơn quá hạn trong mục Công nợ</p>
                      <p className="text-[11px] text-[#64748B] mt-0.5">Kỳ 11/2026 & 12/2026</p>
                    </div>
                    <div className="px-4 py-2.5 hover:bg-slate-50">
                      <p className="font-medium text-[#0F172A]">Có bản ghi chỉ số mới chờ lập hóa đơn</p>
                      <p className="text-[11px] text-[#64748B] mt-0.5">Vui lòng kiểm tra mục Hóa đơn</p>
                    </div>
                  </div>
                </div>
              )}
            </div>

            {/* User Profile Menu */}
            <div className="relative pl-3 border-l border-slate-200">
              <button
                type="button"
                onClick={() => {
                  setProfileOpen((prev) => !prev);
                  setNotifOpen(false);
                }}
                className="flex items-center gap-2.5 rounded-xl py-1 px-1.5 hover:bg-slate-50 transition-colors"
              >
                <div className="w-8 h-8 rounded-full bg-[#0C4A6E] text-white text-xs font-semibold flex items-center justify-center shrink-0 ring-2 ring-slate-100">
                  {user?.initials || 'AB'}
                </div>
                <div className="hidden sm:block text-left leading-tight">
                  <p className="text-xs font-semibold text-[#0F172A]">{user?.fullName || 'Người dùng'}</p>
                  <p className="text-[11px] text-[#64748B]">{user?.roleLabel || 'Nhân viên'}</p>
                </div>
              </button>

              {profileOpen && (
                <div className="absolute right-0 mt-2 w-56 bg-white border border-slate-200 rounded-2xl shadow-lg py-1.5 z-30 text-xs">
                  <div className="px-3.5 py-2 border-b border-slate-100">
                    <p className="font-semibold text-[#0F172A]">{user?.fullName}</p>
                    <p className="text-[11px] text-[#64748B]">@{user?.username} • {user?.roleLabel}</p>
                  </div>
                  <button
                    type="button"
                    onClick={() => {
                      setProfileOpen(false);
                      navigate('/settings');
                    }}
                    className="w-full text-left px-3.5 py-2 text-[#0F172A] hover:bg-slate-50"
                  >
                    Cài đặt hệ thống
                  </button>
                  <button
                    type="button"
                    onClick={logout}
                    className="w-full text-left px-3.5 py-2 text-[#DC2626] hover:bg-red-50"
                  >
                    Đăng xuất
                  </button>
                </div>
              )}
            </div>
          </div>
        </header>

        <main className="flex-1 p-4 sm:p-6 max-w-[1440px] w-full mx-auto">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
