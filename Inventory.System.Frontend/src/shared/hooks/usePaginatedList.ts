import { useCallback, useEffect, useMemo, useState } from "react";
import type { PaginationFilters, PaginationResult } from "../types/pagination.types";
import { isPastLastPage } from "../utils/pagination.ts";

type FetchPage<TFilters, TItem> = (filters: TFilters, signal: AbortSignal) => Promise<PaginationResult<TItem>>;

// Loads a page from the API every time the filters change. fetchPage must be stable (a module function).
export function usePaginatedList<TFilters extends PaginationFilters, TItem>(
  fetchPage: FetchPage<TFilters, TItem>,
  initialFilters: TFilters,
) {
  const [filters, setFilters] = useState(initialFilters);
  const [version, setVersion] = useState(0);
  const request = useMemo(() => ({ filters, version }), [filters, version]);
  const [settled, setSettled] = useState<{ request: typeof request; error: Error | null }>();
  const [data, setData] = useState<PaginationResult<TItem>>({
    items: [], page: initialFilters.page, pageSize: initialFilters.pageSize, total: 0,
  });

  useEffect(() => {
    // Aborting the previous request keeps a slow answer from replacing a newer one.
    const controller = new AbortController();
    fetchPage(request.filters, controller.signal).then(
      (page) => {
        if (controller.signal.aborted) return;
        if (isPastLastPage(page)) {
          setFilters((current) => ({ ...current, page: 1 }));
          return;
        }
        setData(page);
        setSettled({ request, error: null });
      },
      (error: Error) => {
        if (!controller.signal.aborted) setSettled({ request, error });
      },
    );
    return () => controller.abort();
  }, [fetchPage, request]);

  // Any change other than the page starts again at page 1.
  const updateFilters = useCallback((changes: Partial<TFilters>) => {
    setFilters((current) => ({ ...current, ...changes, page: changes.page ?? 1 }));
  }, []);

  // Asks for the same page again, e.g. after creating or editing a record.
  const reload = useCallback(() => setVersion((current) => current + 1), []);

  return {
    data,
    filters,
    loading: settled?.request !== request,
    error: settled?.error ?? null,
    updateFilters,
    reload,
  };
}
