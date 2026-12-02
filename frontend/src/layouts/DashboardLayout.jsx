import React, { useState, useRef, useEffect } from 'react';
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

  const notifRef = useRef(null);
  const profileRef = useRef(null);

  useEffect(() => {
    const onOutside = (e) => {
      if (notifRef.current && !notifRef.current.contains(e.target)) setNotifOpen(false);
      if (profileRef.current && !profileRef.current.contains(e.target)) setProfileOpen(false);
    };
    const onKey = (e) => {
      if (e.key === 'Escape') {
        setNotifOpen(false);
        setProfileOpen(false);
      }
    };
    document.addEventListener('mousedown', onOutside);
    window.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('mousedown', onOutside);
      window.removeEventListener('keydown', onKey);
    };
  }, []);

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
      <div className="flex flex-col h-full bg-white border-r border-[#E2E8F0]">
        <div className={`h-14 border-b border-slate-100 flex items-center shrink-0 ${compact ? 'justify-center px-2' : 'justify-between px-4'}`}>
          <div className="flex items-center gap-2.5 min-w-0">
            <div className="w-8 h-8 rounded-xl bg-[#0284C7] text-white flex items-center justify-center shadow-[0_2px_6px_rgba(2,132,199,0.28)] shrink-0">
              <Droplets className="w-4 h-4" />
            </div>
            {!compact && (
              <div className="min-w-0">
                <span className="text-[14px] font-bold text-[#0F172A] tracking-tight block leading-none">
                  AquaBill
                </span>
                <span className="text-[10px] text-[#64748B] font-medium mt-0.5 block truncate">Water Utility ERP</span>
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

        <nav className="flex-1 overflow-y-auto px-2.5 py-3.5 space-y-5" aria-label="Điều hướng chính">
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
                        `group relative flex items-center ${compact ? 'justify-center px-2' : 'gap-2.5 px-3'} py-2 rounded-lg text-[13px] font-medium transition-all ${
                          isActive
                            ? 'bg-[#0284C7]/[0.08] text-[#0284C7] font-semibold'
                            : 'text-[#64748B] hover:bg-slate-100/70 hover:text-[#0F172A]'
                        }`
                      }
                    >
                      {({ isActive }) => (
                        <>
                          {isActive && (
                            <span className="absolute left-0 top-1/2 -translate-y-1/2 w-[3px] h-4 rounded-r-full bg-[#0284C7]" />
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

        <div className="p-2.5 border-t border-slate-100 space-y-1.5">
          {!compact && (
            <div className="px-3 py-2 rounded-xl bg-[#F8FAFC] border border-[#E2E8F0] flex items-center gap-2.5">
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
            className={`w-full flex items-center ${compact ? 'justify-center px-2' : 'gap-2.5 px-3'} py-2 rounded-lg text-[13px] font-medium text-[#64748B] hover:bg-red-50 hover:text-[#DC2626] transition-colors`}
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
      <aside className={`hidden lg:block fixed inset-y-0 left-0 z-30 transition-all duration-200 ${collapsed ? 'w-20' : 'w-60'}`}>
        {renderSidebar(false)}
      </aside>

      {mobileOpen && (
        <div className="fixed inset-0 z-40 lg:hidden flex animate-overlay-in">
          <div className="fixed inset-0 bg-slate-900/40" onClick={() => setMobileOpen(false)} />
          <aside className="relative w-64 max-w-[82vw] h-full z-50">{renderSidebar(true)}</aside>
        </div>
      )}

      <div className={`flex-1 flex flex-col min-w-0 transition-all duration-200 ${collapsed ? 'lg:pl-20' : 'lg:pl-60'}`}>
        <header className="h-14 bg-white/95 backdrop-blur-sm border-b border-[#E2E8F0] px-4 sm:px-6 flex items-center justify-between gap-4 sticky top-0 z-20 print:hidden">
          <div className="flex items-center gap-3 min-w-0">
            <button
              type="button"
              onClick={() => setMobileOpen(true)}
              className="lg:hidden p-1.5 rounded-lg text-[#64748B] hover:bg-slate-100"
              aria-label="Mở menu"
            >
              <Menu className="w-5 h-5" />
            </button>
            <div className="flex items-center gap-1.5 text-xs text-[#64748B] truncate">
              <span className="hidden sm:inline">AquaBill</span>
              <ChevronRight className="hidden sm:inline w-3.5 h-3.5 text-slate-400" />
              <span className="font-semibold text-[#0F172A] truncate">{currentLabel}</span>
            </div>
          </div>

          <div className="flex items-center gap-2.5">
            <form onSubmit={handleGlobalSearchSubmit} className="hidden md:block relative w-64 lg:w-72">
              <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
              <input
                type="text"
                value={globalSearch}
                onChange={(e) => setGlobalSearch(e.target.value)}
                placeholder="Tìm nhanh khách hàng, mã KH..."
                aria-label="Tìm nhanh khách hàng"
                className="w-full h-8 pl-8 pr-12 text-xs bg-[#F8FAFC] border border-[#E2E8F0] rounded-lg text-[#0F172A] placeholder:text-slate-400 focus:outline-none focus:bg-white focus:border-[#0284C7] transition-colors"
              />
              <span className="absolute right-2 top-1/2 -translate-y-1/2 px-1.5 py-0.5 text-[10px] font-medium text-slate-400 bg-white border border-[#E2E8F0] rounded">
                Enter
              </span>
            </form>

            {/* Notifications */}
            <div className="relative" ref={notifRef}>
              <button
                type="button"
                onClick={() => {
                  setNotifOpen((prev) => !prev);
                  setProfileOpen(false);
                }}
                className="relative p-1.5 rounded-lg border border-transparent hover:border-[#E2E8F0] text-[#64748B] hover:bg-slate-50 hover:text-[#0F172A] transition-colors"
                aria-label="Thông báo"
              >
                <Bell className="w-4 h-4" />
                <span className="absolute top-1.5 right-1.5 w-1.5 h-1.5 rounded-full bg-[#DC2626] ring-2 ring-white" />
              </button>

              {notifOpen && (
                <div className="absolute right-0 mt-2 w-80 bg-white border border-[#E2E8F0] rounded-xl shadow-[0_12px_32px_rgba(15,23,42,0.12)] py-2 z-30 animate-modal-in">
                  <div className="px-4 py-2 border-b border-slate-100 flex items-center justify-between">
                    <span className="text-xs font-semibold text-[#0F172A]">Thông báo hệ thống</span>
                    <span className="text-[11px] text-[#0284C7] font-semibold bg-[#0284C7]/10 px-2 py-0.5 rounded-full">
                      Nhắc việc
                    </span>
                  </div>
                  <div className="divide-y divide-slate-100 text-xs">
                    <button
                      type="button"
                      onClick={() => {
                        setNotifOpen(false);
                        navigate('/debts');
                      }}
                      className="w-full text-left px-4 py-2.5 hover:bg-slate-50 transition-colors"
                    >
                      <p className="font-medium text-[#0F172A]">Kiểm tra hóa đơn quá hạn trong mục Công nợ</p>
                      <p className="text-[11px] text-[#64748B] mt-0.5">Nhấn để mở danh sách công nợ</p>
                    </button>
                    <button
                      type="button"
                      onClick={() => {
                        setNotifOpen(false);
                        navigate('/invoices');
                      }}
                      className="w-full text-left px-4 py-2.5 hover:bg-slate-50 transition-colors"
                    >
                      <p className="font-medium text-[#0F172A]">Có bản ghi chỉ số chờ lập hóa đơn</p>
                      <p className="text-[11px] text-[#64748B] mt-0.5">Nhấn để lập hóa đơn kỳ 12/2026</p>
                    </button>
                  </div>
                </div>
              )}
            </div>

            {/* User Profile */}
            <div className="relative pl-2.5 border-l border-[#E2E8F0]" ref={profileRef}>
              <button
                type="button"
                onClick={() => {
                  setProfileOpen((prev) => !prev);
                  setNotifOpen(false);
                }}
                className="flex items-center gap-2 rounded-lg py-1 px-1.5 hover:bg-slate-50 transition-colors"
              >
                <div className="w-7 h-7 rounded-full bg-[#0C4A6E] text-white text-[11px] font-semibold flex items-center justify-center shrink-0">
                  {user?.initials || 'AB'}
                </div>
                <div className="hidden sm:block text-left leading-tight">
                  <p className="text-xs font-semibold text-[#0F172A]">{user?.fullName || 'Người dùng'}</p>
                  <p className="text-[10px] text-[#64748B]">{user?.roleLabel || 'Nhân viên'}</p>
                </div>
              </button>

              {profileOpen && (
                <div className="absolute right-0 mt-2 w-56 bg-white border border-[#E2E8F0] rounded-xl shadow-[0_12px_32px_rgba(15,23,42,0.12)] py-1.5 z-30 text-xs animate-modal-in">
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
                    className="w-full text-left px-3.5 py-2 text-[#0F172A] hover:bg-slate-50 transition-colors"
                  >
                    Cài đặt hệ thống
                  </button>
                  <button
                    type="button"
                    onClick={logout}
                    className="w-full text-left px-3.5 py-2 text-[#DC2626] hover:bg-red-50 transition-colors"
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
