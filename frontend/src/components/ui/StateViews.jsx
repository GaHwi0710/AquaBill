import React from 'react';
import { Inbox, AlertCircle, RefreshCw } from 'lucide-react';
import { Button } from './Button';

export function LoadingState({ rows = 5 }) {
  return (
    <div className="p-5 space-y-3" aria-label="Đang tải dữ liệu">
      {Array.from({ length: rows }).map((_, i) => (
        <div key={i} className="flex items-center gap-4 animate-pulse">
          <div className="h-4 bg-slate-200/80 rounded w-24" />
          <div className="h-4 bg-slate-200/80 rounded flex-1" />
          <div className="h-4 bg-slate-200/80 rounded w-32" />
          <div className="h-4 bg-slate-200/80 rounded w-20" />
        </div>
      ))}
    </div>
  );
}

export function EmptyState({
  title = 'Chưa có dữ liệu',
  description = 'Không tìm thấy bản ghi nào phù hợp với điều kiện lọc hiện tại.',
  action,
}) {
  return (
    <div className="py-12 px-6 text-center flex flex-col items-center">
      <div className="w-12 h-12 rounded-xl bg-slate-100 text-slate-400 flex items-center justify-center mb-3">
        <Inbox className="w-6 h-6" />
      </div>
      <h4 className="text-sm font-semibold text-[#172B3A]">{title}</h4>
      <p className="text-xs text-[#64748B] mt-1 max-w-sm">{description}</p>
      {action && <div className="mt-4">{action}</div>}
    </div>
  );
}

export function ErrorState({
  title = 'Không thể tải dữ liệu',
  message = 'Đã xảy ra lỗi khi kết nối máy chủ. Vui lòng thử lại.',
  onRetry,
}) {
  return (
    <div className="py-12 px-6 text-center flex flex-col items-center">
      <div className="w-12 h-12 rounded-xl bg-[#DC2626]/10 text-[#DC2626] flex items-center justify-center mb-3">
        <AlertCircle className="w-6 h-6" />
      </div>
      <h4 className="text-sm font-semibold text-[#172B3A]">{title}</h4>
      <p className="text-xs text-[#64748B] mt-1 max-w-sm">{message}</p>
      {onRetry && (
        <Button variant="outline" size="sm" className="mt-4" onClick={onRetry}>
          <RefreshCw className="w-3.5 h-3.5" />
          Thử lại
        </Button>
      )}
    </div>
  );
}
