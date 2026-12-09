import { useEffect, useState } from "react";
import { Select } from "antd";
import { errorText } from "../../../shared/format";
import { useDebouncedValue } from "../../../shared/hooks/useDebouncedValue";
import type { ProductListItem } from "../../../shared/types/product.types";
import { getProducts } from "../../products/productsApi";

type ProductPickerProps = {
  onPick: (product: ProductListItem) => void;
  placeholder?: string;
  autoFocus?: boolean;
  // Where to look for the products; must not change between renders
  search?: (text: string, signal: AbortSignal) => Promise<ProductListItem[]>;
};

type Search = {
  text: string;
  products: ProductListItem[];
  error: string | null;
};

const searchApi = async (text: string, signal: AbortSignal) =>
  (await getProducts({ page: 1, pageSize: 10, search: text, isActive: true }, signal)).items;

// Searches active products in the API as the user types; inactive products cannot get stock changes.
export function ProductPicker({
  onPick,
  placeholder,
  autoFocus,
  search: searchIn = searchApi,
}: ProductPickerProps) {
  const [text, setText] = useState("");
  const [search, setSearch] = useState<Search>();

  const query = useDebouncedValue(text);

  useEffect(() => {
    // Aborting keeps a slow answer from replacing a newer one
    const controller = new AbortController();
    searchIn(query, controller.signal).then(
      (products) => !controller.signal.aborted && setSearch({ text: query, products, error: null }),
      (failure) => !controller.signal.aborted && setSearch({ text: query, products: [], error: errorText(failure) }),
    );
    return () => controller.abort();
  }, [query, searchIn]);

  const loading = search?.text !== text;
  // Enter picks the first option, so the ones of the previous search must not stay while the new one loads
  const products = loading ? [] : search.products;

  return (
    <Select<number>
      showSearch={{ filterOption: false, onSearch: setText }}
      // Always empty: after each pick it is ready for the next product
      value={null}
      placeholder={placeholder}
      autoFocus={autoFocus}
      loading={loading}
      status={search?.error ? "error" : undefined}
      notFoundContent={
        search?.error ?? (loading ? "Buscando…" : "Sin productos activos")
      }
      options={products.map((product) => ({
        value: product.id,
        label: `${product.name} · ${product.barcode} (${product.stockQuantity} uds.)`,
      }))}
      onChange={(productId) => {
        const product = products.find((item) => item.id === productId);
        if (product) onPick(product);
      }}
    />
  );
}
