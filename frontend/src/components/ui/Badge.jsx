import React from 'react';

const TONES = {
  neutral: 'bg-slate-100 text-slate-700 border-slate-200',
  primary: 'bg-[#0284C7]/10 text-[#0284C7] border-[#0284C7]/20',
  secondary: 'bg-[#0C4A6E]/10 text-[#0C4A6E] border-[#0C4A6E]/20',
  success: 'bg-[#16A34A]/10 text-[#16A34A] border-[#16A34A]/20',
  warning: 'bg-[#D97706]/10 text-[#D97706] border-[#D97706]/20',
  danger: 'bg-[#DC2626]/10 text-[#DC2626] border-[#DC2626]/20',
};

export function Badge({ children, tone = 'neutral', className = '' }) {
  return (
    <span
      className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-medium border ${
        TONES[tone] || TONES.neutral
      } ${className}`}
    >
      {children}
    </span>
  );
}
