import React from 'react';
import { Loader2 } from 'lucide-react';

const VARIANTS = {
  primary:
    'bg-[#0284C7] text-white hover:bg-[#0369A1] active:bg-[#075985] focus-visible:ring-[#0284C7]/30 border border-[#0284C7] shadow-[0_1px_2px_rgba(2,132,199,0.2)]',
  secondary:
    'bg-[#0C4A6E] text-white hover:bg-[#082F49] active:bg-[#082F49] focus-visible:ring-[#0C4A6E]/30 border border-[#0C4A6E] shadow-sm',
  outline:
    'bg-white text-[#0F172A] border border-[#E2E8F0] hover:bg-slate-50 hover:border-slate-300 active:bg-slate-100 focus-visible:ring-slate-200 shadow-[0_1px_2px_rgba(15,23,42,0.03)]',
  ghost:
    'bg-transparent text-[#64748B] hover:bg-slate-100 hover:text-[#0F172A] active:bg-slate-200/70 focus-visible:ring-slate-200 border border-transparent',
  danger:
    'bg-[#DC2626] text-white hover:bg-[#B91C1C] active:bg-[#991B1B] focus-visible:ring-[#DC2626]/30 border border-[#DC2626] shadow-sm',
  success:
    'bg-[#16A34A] text-white hover:bg-[#15803D] active:bg-[#166534] focus-visible:ring-[#16A34A]/30 border border-[#16A34A] shadow-sm',
};

const SIZES = {
  sm: 'h-8 px-3 text-xs rounded-lg gap-1.5',
  md: 'h-9 px-3.5 text-[13px] rounded-lg gap-2',
  lg: 'h-10 px-5 text-sm rounded-xl gap-2',
  icon: 'h-8 w-8 p-0 rounded-lg justify-center',
};

export function Button({
  children,
  variant = 'primary',
  size = 'md',
  className = '',
  disabled = false,
  loading = false,
  type = 'button',
  ...props
}) {
  return (
    <button
      type={type}
      disabled={disabled || loading}
      className={`inline-flex items-center justify-center font-medium transition-all duration-150 focus:outline-none focus-visible:ring-2 disabled:opacity-50 disabled:cursor-not-allowed whitespace-nowrap ${
        VARIANTS[variant] || VARIANTS.primary
      } ${SIZES[size] || SIZES.md} ${className}`}
      {...props}
    >
      {loading && <Loader2 className="w-3.5 h-3.5 animate-spin shrink-0" />}
      {children}
    </button>
  );
}
