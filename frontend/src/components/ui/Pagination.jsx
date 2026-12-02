import React from 'react';
import { ChevronLeft, ChevronRight } from 'lucide-react';
import { Button } from './Button';

export function Pagination({ page, totalPages, totalItems, pageSize, onPageChange }) {
  if (totalItems === 0) return null;

  const start = (page - 1) * pageSize + 1;
  const end = Math.min(page * pageSize, totalItems);

  return (
    <div className="px-5 py-3.5 border-t border-slate-100 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-3 text-xs text-[#64748B]">
      <div>
        Hiển thị <span className="font-medium text-[#172B3A]">{start}</span>–
        <span className="font-medium text-[#172B3A]">{end}</span> trong tổng số{' '}
        <span className="font-medium text-[#172B3A]">{totalItems}</span> bản ghi
      </div>

      <div className="flex items-center gap-1.5">
        <Button
          variant="outline"
          size="sm"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
        >
          <ChevronLeft className="w-3.5 h-3.5" />
          Trước
        </Button>

        {Array.from({ length: totalPages }, (_, idx) => idx + 1).map((p) => (
          <button
            key={p}
            type="button"
            onClick={() => onPageChange(p)}
            className={`h-8 min-w-[32px] px-2.5 rounded-lg text-xs font-medium transition-colors ${
              p === page
                ? 'bg-[#0284C7] text-white'
                : 'bg-white border border-slate-200 text-[#172B3A] hover:bg-slate-50'
            }`}
          >
            {p}
          </button>
        ))}

        <Button
          variant="outline"
          size="sm"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
        >
          Sau
          <ChevronRight className="w-3.5 h-3.5" />
        </Button>
      </div>
    </div>
  );
}
