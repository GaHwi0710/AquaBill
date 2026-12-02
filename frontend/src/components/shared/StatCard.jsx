import React from 'react';
import { Card } from '../ui/Card';

export function StatCard({ title, value, subtitle, icon: Icon, trend, tone = 'primary' }) {
  const iconToneMap = {
    primary: 'bg-[#0284C7]/10 text-[#0284C7] ring-1 ring-[#0284C7]/15',
    secondary: 'bg-[#0C4A6E]/10 text-[#0C4A6E] ring-1 ring-[#0C4A6E]/15',
    success: 'bg-[#16A34A]/10 text-[#16A34A] ring-1 ring-[#16A34A]/15',
    warning: 'bg-[#D97706]/10 text-[#D97706] ring-1 ring-[#D97706]/15',
    danger: 'bg-[#DC2626]/10 text-[#DC2626] ring-1 ring-[#DC2626]/15',
  };

  const isPositive = trend && trend.startsWith('+');
  const isNegative = trend && trend.startsWith('-');

  return (
    <Card className="p-5 hover:border-slate-300/90 transition-all duration-150">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0 flex-1">
          <div className="flex items-center gap-2">
            <p className="text-xs font-medium text-[#64748B] truncate">{title}</p>
          </div>
          <p className="text-[26px] font-bold text-[#172B3A] mt-2 tracking-[-0.02em] leading-none tabular-nums truncate">
            {value}
          </p>
          {(subtitle || trend) && (
            <div className="flex items-center gap-2 mt-3 text-xs">
              {trend && (
                <span
                  className={`inline-flex items-center px-2 py-0.5 rounded-full text-[11px] font-semibold tabular-nums ${
                    isPositive
                      ? 'bg-[#16A34A]/10 text-[#16A34A]'
                      : isNegative
                        ? 'bg-[#DC2626]/10 text-[#DC2626]'
                        : 'bg-slate-100 text-[#64748B]'
                  }`}
                >
                  {trend}
                </span>
              )}
              {subtitle && <span className="text-[#64748B] truncate">{subtitle}</span>}
            </div>
          )}
        </div>
        {Icon && (
          <div
            className={`w-10 h-10 rounded-xl flex items-center justify-center shrink-0 ${
              iconToneMap[tone] || iconToneMap.primary
            }`}
          >
            <Icon className="w-5 h-5" />
          </div>
        )}
      </div>
    </Card>
  );
}
