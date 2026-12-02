import { useState, useMemo } from 'react';

export function useDataTable(items, { pageSize = 6, filterFn } = {}) {
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);

  const filtered = useMemo(() => {
    if (!filterFn) return items;
    return items.filter((item) => filterFn(item, search.trim().toLowerCase()));
  }, [items, search, filterFn]);

  const totalItems = filtered.length;
  const totalPages = Math.max(1, Math.ceil(totalItems / pageSize));
  const safePage = Math.min(page, totalPages);

  const pagedData = useMemo(() => {
    const start = (safePage - 1) * pageSize;
    return filtered.slice(start, start + pageSize);
  }, [filtered, safePage, pageSize]);

  const handleSearchChange = (val) => {
    setSearch(val);
    setPage(1);
  };

  return {
    search,
    setSearch: handleSearchChange,
    page: safePage,
    setPage,
    pageSize,
    totalItems,
    pagedData,
    filtered,
  };
}
