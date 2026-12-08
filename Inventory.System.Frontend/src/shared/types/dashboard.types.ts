// day is a local calendar day (YYYY-MM-DD).
export type DailySales = {
  day: string;
  salesCount: number;
  amount: number;
};

export type LowStockProduct = {
  id: number;
  name: string;
  stockQuantity: number;
};

// days has the last 7, the last one is today. lowStockProducts has only the first ones; lowStockCount counts them all.
export type DashboardSummary = {
  days: DailySales[];
  products: { totalCount: number; activeCount: number; lowStockCount: number };
  lowStockMax: number;
  lowStockProducts: LowStockProduct[];
};
