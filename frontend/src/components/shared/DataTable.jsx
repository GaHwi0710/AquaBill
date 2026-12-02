import React from 'react';
import { Search } from 'lucide-react';
import { Card } from '../ui/Card';
import { Input } from '../ui/Input';
import { Pagination } from '../ui/Pagination';
import { LoadingState, EmptyState, ErrorState } from '../ui/StateViews';

export function DataTable({
  columns,
  data,
  loading = false,
  error = null,
  onRetry,
  searchValue = '',
  onSearchChange,
  searchPlaceholder = 'Tìm kiếm...',
  filters,
  toolbarActions,
  page = 1,
  pageSize = 8,
  totalItems = 0,
  onPageChange,
  emptyTitle,
  emptyDescription,
  emptyAction,
}) {
  const totalPages = Math.max(1, Math.ceil(totalItems / pageSize));

  return (
    <Card className="overflow-hidden border-[#E2E8F0]">
      {(onSearchChange || filters || toolbarActions) && (
        <div className="p-3.5 sm:p-4 border-b border-[#E2E8F0]/80 bg-white flex flex-col lg:flex-row lg:items-center justify-between gap-3">
          <div className="flex flex-col sm:flex-row sm:items-center gap-2.5 flex-1 min-w-0">
            {onSearchChange && (
              <div className="relative w-full sm:max-w-xs">
                <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2 pointer-events-none" />
                <Input
                  value={searchValue}
                  onChange={(e) => onSearchChange(e.target.value)}
                  placeholder={searchPlaceholder}
                  aria-label={searchPlaceholder}
                  className="pl-9 rounded-lg bg-[#F8FAFC] border-[#E2E8F0] focus:bg-white"
                />
              </div>
            )}
            {filters && <div className="flex flex-wrap items-center gap-2">{filters}</div>}
          </div>
          {toolbarActions && <div className="flex items-center gap-2 shrink-0">{toolbarActions}</div>}
        </div>
      )}

      {loading ? (
        <LoadingState rows={6} />
      ) : error ? (
        <ErrorState message={error} onRetry={onRetry} />
      ) : data.length === 0 ? (
        <EmptyState title={emptyTitle} description={emptyDescription} action={emptyAction} />
      ) : (
        <>
          <div className="overflow-x-auto max-h-[560px] overflow-y-auto">
            <table className="w-full text-left border-collapse">
              <thead className="sticky top-0 z-10 bg-[#F8FAFC]/95 backdrop-blur-sm border-b border-[#E2E8F0]">
                <tr>
                  {columns.map((col) => (
                    <th
                      key={col.key}
                      className={`px-4 py-3 text-[11px] font-semibold uppercase tracking-wider text-[#64748B] whitespace-nowrap ${
                        col.align === 'right' ? 'text-right' : col.align === 'center' ? 'text-center' : 'text-left'
                      }`}
                    >
                      {col.label}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-[13px] tabular-nums bg-white">
                {data.map((row, rowIndex) => (
                  <tr key={row.id || rowIndex} className="hover:bg-[#F8FAFC] transition-colors">
                    {columns.map((col) => (
                      <td
                        key={col.key}
                        className={`px-4 py-3.5 text-[#0F172A] align-middle ${
                          col.align === 'right' ? 'text-right' : col.align === 'center' ? 'text-center' : 'text-left'
                        }`}
                      >
                        {col.render ? col.render(row) : row[col.key]}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {onPageChange && (
            <Pagination
              page={page}
              totalPages={totalPages}
              totalItems={totalItems}
              pageSize={pageSize}
              onPageChange={onPageChange}
            />
          )}
        </>
      )}
    </Card>
  );
}
