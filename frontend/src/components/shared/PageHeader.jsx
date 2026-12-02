import React from 'react';
import { ChevronRight } from 'lucide-react';
import { Link } from 'react-router-dom';

export function PageHeader({ title, description, breadcrumbs = [], actions }) {
  return (
    <div className="mb-6 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
      <div>
        {breadcrumbs.length > 0 && (
          <nav className="flex items-center gap-1.5 text-xs text-[#64748B] mb-1.5" aria-label="Breadcrumb">
            {breadcrumbs.map((item, idx) => (
              <React.Fragment key={item.label}>
                {idx > 0 && <ChevronRight className="w-3.5 h-3.5 text-slate-400" />}
                {item.to ? (
                  <Link to={item.to} className="hover:text-[#0284C7] transition-colors">
                    {item.label}
                  </Link>
                ) : (
                  <span className="text-[#172B3A] font-medium">{item.label}</span>
                )}
              </React.Fragment>
            ))}
          </nav>
        )}
        <h1 className="text-xl font-semibold text-[#172B3A] tracking-tight">{title}</h1>
        {description && <p className="text-sm text-[#64748B] mt-0.5">{description}</p>}
      </div>
      {actions && <div className="flex items-center gap-2.5 shrink-0">{actions}</div>}
    </div>
  );
}
