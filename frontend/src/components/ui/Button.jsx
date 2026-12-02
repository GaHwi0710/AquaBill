import React from 'react';

const VARIANTS = {
  primary:
    'bg-[#0284C7] text-white hover:bg-[#0369A1] active:bg-[#075985] focus:ring-[#0284C7]/25 border border-[#0284C7] shadow-[0_1px_2px_rgba(2,132,199,0.2)]',
  secondary:
    'bg-[#0C4A6E] text-white hover:bg-[#082F49] focus:ring-[#0C4A6E]/25 border border-[#0C4A6E] shadow-sm',
  outline:
    'bg-white text-[#172B3A] border border-slate-200 hover:bg-slate-50 hover:border-slate-300 focus:ring-slate-200 shadow-[0_1px_2px_rgba(15,23,42,0.03)]',
  ghost:
    'bg-transparent text-[#64748B] hover:bg-slate-100 hover:text-[#172B3A] border border-transparent',
  danger:
    'bg-[#DC2626] text-white hover:bg-[#B91C1C] focus:ring-[#DC2626]/25 border border-[#DC2626] shadow-sm',
  success:
    'bg-[#16A34A] text-white hover:bg-[#15803D] focus:ring-[#16A34A]/25 border border-[#16A34A] shadow-sm',
};

const SIZES = {
  sm: 'h-8 px-3 text-xs rounded-xl gap-1.5',
  md: 'h-9 px-4 text-sm rounded-xl gap-2',
  lg: 'h-10 px-5 text-sm rounded-xl gap-2',
  icon: 'h-8 w-8 p-0 rounded-lg justify-center',
};

export function Button({
  children,
  variant = 'primary',
  size = 'md',
  className = '',
  disabled = false,
  type = 'button',
  ...props
}) {
  return (
    <button
      type={type}
      disabled={disabled}
      className={`inline-flex items-center justify-center font-medium transition-all duration-150 focus:outline-none focus:ring-2 disabled:opacity-50 disabled:cursor-not-allowed whitespace-nowrap ${
        VARIANTS[variant] || VARIANTS.primary
      } ${SIZES[size] || SIZES.md} ${className}`}
      {...props}
    >
      {children}
    </button>
  );
}
