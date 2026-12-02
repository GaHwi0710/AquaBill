import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Droplets, Lock, User, ArrowRight, CheckCircle2, ShieldCheck, BarChart3 } from 'lucide-react';
import { useAuth } from '../context/AuthContext';
import { Button } from '../components/ui/Button';
import { FormField, Input } from '../components/ui/Input';

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [username, setUsername] = useState('kieugiahuy');
  const [password, setPassword] = useState('123456');
  const [errors, setErrors] = useState({});

  const handleSubmit = async (e) => {
    e.preventDefault();
    const nextErrors = {};
    if (!username.trim()) nextErrors.username = 'Vui lòng nhập tên đăng nhập';
    if (!password.trim() || password.length < 4) nextErrors.password = 'Mật khẩu tối thiểu 4 ký tự';

    if (Object.keys(nextErrors).length > 0) {
      setErrors(nextErrors);
      return;
    }

    await login({ username: username.trim(), password });
    navigate('/', { replace: true });
  };

  return (
    <div className="min-h-screen bg-[#F8FAFC] grid grid-cols-1 lg:grid-cols-12">
      {/* Left Dribbble-style Light Architectural Preview Panel */}
      <div className="hidden lg:flex lg:col-span-6 bg-[#F1F5F9] border-r border-slate-200/80 p-12 flex-col justify-between">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-[#0284C7] text-white flex items-center justify-center shadow-sm">
            <Droplets className="w-5 h-5" />
          </div>
          <div>
            <span className="text-base font-bold text-[#172B3A] block leading-none">AquaBill</span>
            <span className="text-xs text-[#64748B]">Water Billing & Management System</span>
          </div>
        </div>

        <div className="max-w-md space-y-6">
          <div>
            <span className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-semibold bg-white border border-slate-200 text-[#0284C7] mb-4">
              Enterprise Water Utility ERP
            </span>
            <h2 className="text-3xl font-bold text-[#172B3A] tracking-tight leading-snug">
              Quản lý cấp nước, biểu giá bậc thang và công nợ tập trung.
            </h2>
            <p className="text-sm text-[#64748B] mt-3 leading-relaxed">
              Chuẩn hóa quy trình từ ghi nhận chỉ số đồng hồ, tính tiền lũy tiến theo nhóm khách hàng đến xuất hóa đơn và đối soát doanh thu.
            </p>
          </div>

          {/* Mini Dribbble Preview Card */}
          <div className="bg-white border border-slate-200/90 rounded-2xl p-5 shadow-[0_4px_16px_rgba(15,23,42,0.04)] space-y-4">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-[#64748B]">Kỳ thanh toán 12/2026</span>
              <span className="text-[11px] font-semibold text-[#16A34A] bg-[#16A34A]/10 px-2 py-0.5 rounded-full">
                +6,6% doanh thu
              </span>
            </div>
            <div className="grid grid-cols-2 gap-3">
              <div className="p-3 rounded-xl bg-[#F8FAFC] border border-slate-200/70">
                <p className="text-[11px] text-[#64748B]">Doanh thu kỳ</p>
                <p className="text-lg font-bold text-[#172B3A] mt-1 tabular-nums">54.600.000 đ</p>
              </div>
              <div className="p-3 rounded-xl bg-[#F8FAFC] border border-slate-200/70">
                <p className="text-[11px] text-[#64748B]">Sản lượng cấp</p>
                <p className="text-lg font-bold text-[#0284C7] mt-1 tabular-nums">5.180 m³</p>
              </div>
            </div>
            <div className="flex items-center gap-4 pt-1 text-xs text-[#64748B]">
              <span className="inline-flex items-center gap-1.5">
                <CheckCircle2 className="w-3.5 h-3.5 text-[#16A34A]" /> Tính tiền tự động
              </span>
              <span className="inline-flex items-center gap-1.5">
                <ShieldCheck className="w-3.5 h-3.5 text-[#0284C7]" /> Phân quyền 5 vai trò
              </span>
              <span className="inline-flex items-center gap-1.5">
                <BarChart3 className="w-3.5 h-3.5 text-[#0C4A6E]" /> Báo cáo trực quan
              </span>
            </div>
          </div>
        </div>

        <p className="text-xs text-[#64748B]">
          © 2026 AquaBill Team • Trường Đại học Tài chính – Ngân hàng Hà Nội
        </p>
      </div>

      {/* Right Login Form */}
      <div className="lg:col-span-6 flex items-center justify-center p-6 sm:p-10">
        <div className="w-full max-w-md bg-white border border-slate-200/90 rounded-2xl shadow-[0_1px_3px_rgba(15,23,42,0.04),0_8px_24px_rgba(15,23,42,0.03)] p-8">
          <div className="lg:hidden flex items-center gap-3 mb-6">
            <div className="w-10 h-10 rounded-xl bg-[#0284C7] text-white flex items-center justify-center">
              <Droplets className="w-5 h-5" />
            </div>
            <div>
              <h1 className="text-lg font-bold text-[#172B3A] leading-tight">AquaBill</h1>
              <p className="text-xs text-[#64748B]">Water Billing & Management System</p>
            </div>
          </div>

          <div className="mb-6">
            <h1 className="text-xl font-bold text-[#172B3A] tracking-tight">Đăng nhập hệ thống</h1>
            <p className="text-sm text-[#64748B] mt-1">
              Nhập thông tin tài khoản nhân sự để truy cập bàn làm việc.
            </p>
          </div>

          <form onSubmit={handleSubmit} className="space-y-4">
            <FormField label="Tên đăng nhập" required error={errors.username}>
              <div className="relative">
                <User className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
                <Input
                  value={username}
                  onChange={(e) => {
                    setUsername(e.target.value);
                    setErrors((prev) => ({ ...prev, username: '' }));
                  }}
                  placeholder="Nhập tên đăng nhập"
                  className="pl-9"
                  error={errors.username}
                />
              </div>
            </FormField>

            <FormField label="Mật khẩu" required error={errors.password}>
              <div className="relative">
                <Lock className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
                <Input
                  type="password"
                  value={password}
                  onChange={(e) => {
                    setPassword(e.target.value);
                    setErrors((prev) => ({ ...prev, password: '' }));
                  }}
                  placeholder="Nhập mật khẩu"
                  className="pl-9"
                  error={errors.password}
                />
              </div>
            </FormField>

            <Button type="submit" className="w-full h-10 mt-2">
              Đăng nhập vào hệ thống
              <ArrowRight className="w-4 h-4" />
            </Button>
          </form>

          <div className="mt-6 pt-5 border-t border-slate-100 text-xs text-[#64748B] flex items-center justify-between">
            <span>
              Tài khoản mẫu: <strong className="text-[#172B3A]">kieugiahuy</strong> / <strong className="text-[#172B3A]">123456</strong>
            </span>
            <span className="text-[#0284C7] font-semibold">v1.0 ERP</span>
          </div>
        </div>
      </div>
    </div>
  );
}
