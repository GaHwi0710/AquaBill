import React from 'react';

export function FormField({ label, error, required = false, hint, children }) {
  return (
    <div className="space-y-1.5">
      {label && (
        <label className="block text-xs font-medium text-[#172B3A]">
          {label}
          {required && <span className="text-[#DC2626] ml-0.5">*</span>}
        </label>
      )}
      {children}
      {error && <p className="text-xs text-[#DC2626]">{error}</p>}
      {!error && hint && <p className="text-xs text-[#64748B]">{hint}</p>}
    </div>
  );
}

const baseInputClass =
  'w-full h-9 px-3 text-sm bg-white border border-slate-200 rounded-lg text-[#172B3A] placeholder:text-slate-400 focus:outline-none focus:border-[#0284C7] focus:ring-2 focus:ring-[#0284C7]/15 disabled:bg-slate-50 disabled:text-slate-500 transition-colors';

export function Input({ className = '', error, ...props }) {
  return (
    <input
      className={`${baseInputClass} ${error ? 'border-[#DC2626] focus:border-[#DC2626] focus:ring-[#DC2626]/15' : ''} ${className}`}
      {...props}
    />
  );
}

export function Select({ className = '', error, children, ...props }) {
  return (
    <select
      className={`${baseInputClass} ${error ? 'border-[#DC2626] focus:border-[#DC2626] focus:ring-[#DC2626]/15' : ''} ${className}`}
      {...props}
    >
      {children}
    </select>
  );
}

export function Textarea({ className = '', error, rows = 3, ...props }) {
  return (
    <textarea
      rows={rows}
      className={`w-full px-3 py-2 text-sm bg-white border border-slate-200 rounded-lg text-[#172B3A] placeholder:text-slate-400 focus:outline-none focus:border-[#0284C7] focus:ring-2 focus:ring-[#0284C7]/15 disabled:bg-slate-50 transition-colors ${
        error ? 'border-[#DC2626]' : ''
      } ${className}`}
      {...props}
    />
  );
}
