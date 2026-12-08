import { useEffect, useState } from "react";
import { Select } from "antd";
import { errorText } from "../../../shared/format";
import { useDebouncedValue } from "../../../shared/hooks/useDebouncedValue";
import type { ProductListItem } from "../../../shared/types/product.types";
import { getProducts } from "../../products/productsApi";

type ProductPickerProps = {
  // Given by Form.Item when the picker is a form field; null keeps it empty
  value?: number | null;
  onChange?: (productId: number) => void;
  onPick?: (product: ProductListItem) => void;
  initialProduct?: ProductListItem;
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
  value,
  onChange,
  onPick,
  initialProduct,
  placeholder,
  autoFocus,
  search: searchIn = searchApi,
}: ProductPickerProps) {
  const [text, setText] = useState("");
  const [search, setSearch] = useState<Search>();
  // Kept so the chosen product keeps its label when a new search leaves it out of the options
  const [picked, setPicked] = useState(initialProduct);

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
  const products = search?.products ?? [];
  const options =
    picked && !products.some((product) => product.id === picked.id)
      ? [picked, ...products]
      : products;

  return (
    <Select<number>
      showSearch={{ filterOption: false, onSearch: setText }}
      value={value}
      placeholder={placeholder}
      autoFocus={autoFocus}
      loading={loading}
      status={search?.error ? "error" : undefined}
      notFoundContent={
        search?.error ?? (loading ? "Buscando…" : "Sin productos activos")
      }
      options={options.map((product) => ({
        value: product.id,
        label: `${product.name} · ${product.barcode} (${product.stockQuantity} uds.)`,
      }))}
      onChange={(productId) => {
        const product = options.find((item) => item.id === productId);
        if (product) {
          setPicked(product);
          onPick?.(product);
        }
        onChange?.(productId);
      }}
    />
  );
}
