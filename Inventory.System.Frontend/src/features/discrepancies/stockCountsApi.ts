import { apiRequest, jsonBody, toQueryString } from "../../shared/api/apiRequest.ts";
import type { PaginationResult, SortDirection } from "../../shared/types/pagination.types";
import type { ProductListItem, ProductOrderBy } from "../../shared/types/product.types";
import type {
  CreatedStockCountResponse,
  RegisterStockCountRequest,
  ResolveStockCountRequest,
  StockCountDetail,
  StockCountFilters,
  StockCountListItem,
} from "../../shared/types/stockCount.types";
import { toInstantRange } from "../../shared/utils/dateRange.ts";
import { getProducts } from "../products/productsApi.ts";

const stockCounts = "/api/stock-counts";

export function getStockCounts({ from, to, ...filters }: StockCountFilters, signal?: AbortSignal) {
  return apiRequest<PaginationResult<StockCountListItem>>(
    stockCounts + toQueryString({ ...filters, ...toInstantRange({ from, to }) }),
    { signal },
  );
}

export function getStockCount(id: string) {
  return apiRequest<StockCountDetail>(`${stockCounts}/${id}`);
}

export function registerStockCount(request: RegisterStockCountRequest) {
  return apiRequest<CreatedStockCountResponse>(stockCounts, jsonBody("POST", request));
}

export function resolveStockCount(id: string, request: ResolveStockCountRequest) {
  return apiRequest<void>(`${stockCounts}/${id}/resolutions`, jsonBody("POST", request));
}

// Every active product by name: the API gives at most 100 per page.
export async function getActiveProducts() {
  // By id, so a product that moved between pages while loading is not listed twice
  const products = new Map<number, ProductListItem>();
  for (let page = 1; ; page++) {
    const result = await getProducts({
      page,
      pageSize: 100,
      isActive: true,
      // String values instead of the enums: the node test runner cannot load TypeScript enums
      orderBy: "Name" as ProductOrderBy,
      orderDirection: "Ascending" as SortDirection,
    });
    result.items.forEach((product) => products.set(product.id, product));
    if (page * result.pageSize >= result.total) return [...products.values()];
  }
}
