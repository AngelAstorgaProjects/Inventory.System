import type { ProductListItem } from "../../../shared/types/product.types";
import type { RegisterStockCountRequest } from "../../../shared/types/stockCount.types";
import { normalize } from "../../../shared/format.ts";

// Same limits as the API: StockCount.MaxItems and the int of counted_stock
export const maxProducts = 5_000;
const countedMax = 2_147_483_647;

// Product id → counted units. A product without an entry is not counted, which is not the same as 0.
export type CountDraft = Record<number, number>;

export function setCounted(
  draft: CountDraft,
  productId: number,
  counted: number | null,
): CountDraft {
  const next = { ...draft };
  if (counted === null) delete next[productId];
  else next[productId] = counted;
  return next;
}

// null while the product is not counted
export function differenceOf(draft: CountDraft, product: ProductListItem) {
  const counted = draft[product.id];
  return counted === undefined ? null : counted - product.stockQuantity;
}

export function countSummary(products: ProductListItem[], draft: CountDraft) {
  const differences = products
    .map((product) => differenceOf(draft, product))
    .filter((difference) => difference !== null);
  return {
    counted: differences.length,
    differences: differences.filter((difference) => difference !== 0).length,
  };
}

// Names the product: it may be on another page of the list
export function countError(products: ProductListItem[], draft: CountDraft) {
  if (countSummary(products, draft).counted > maxProducts) return countText.tooMany;
  const invalid = products.find(({ id }) => {
    const counted = draft[id];
    return counted !== undefined && !(Number.isInteger(counted) && counted >= 0 && counted <= countedMax);
  });
  return invalid ? countText.invalidCounted(invalid.name) : null;
}

export function searchProducts(products: ProductListItem[], search: string) {
  const text = normalize(search.trim());
  return products.filter(
    (product) =>
      normalize(product.name).includes(text) ||
      normalize(product.barcode).includes(text),
  );
}

// Only the products still listed: one deactivated since the draft was saved is left out
export function toCountRequest(
  products: ProductListItem[],
  draft: CountDraft,
): RegisterStockCountRequest {
  return {
    lines: products
      .filter((product) => draft[product.id] !== undefined)
      .map((product) => ({
        productId: product.id,
        countedStock: draft[product.id],
      })),
  };
}

// The draft lives in this browser until the count is finished. One per user, so nobody continues someone else's count.
const draftKey = (userId: number) => `easysell-stock-count-${userId}`;

// Empty when there is no draft, it is damaged or the browser does not allow storage
export function loadDraft(userId: number): CountDraft {
  try {
    const draft: unknown = JSON.parse(
      localStorage.getItem(draftKey(userId)) ?? "{}",
    );
    if (typeof draft !== "object" || draft === null) return {};
    return Object.fromEntries(
      Object.entries(draft).filter(
        ([, counted]) => Number.isInteger(counted) && counted >= 0,
      ),
    );
  } catch {
    return {};
  }
}

// False when the browser does not allow storage: the count goes on, but a reload loses it
export function saveDraft(userId: number, draft: CountDraft) {
  try {
    if (Object.keys(draft).length)
      localStorage.setItem(draftKey(userId), JSON.stringify(draft));
    else localStorage.removeItem(draftKey(userId));
    return true;
  } catch {
    return false;
  }
}

export const countText = {
  title: "Nuevo conteo",
  searchPlaceholder: "Buscar por nombre o código…",
  finishButton: "Terminar conteo",
  progress: (counted: number, total: number, differences: number) =>
    `${counted} de ${total} contados · ${differences} con diferencia`,
  confirm: (counted: number, total: number, differences: number) =>
    `Contaste ${counted} de ${total} productos, ${differences} con diferencia. ` +
    "Los productos sin contar no se guardan y el conteo ya no se podrá editar.",
  tooMany: `Un conteo admite máximo ${maxProducts.toLocaleString("es-MX")} productos.`,
  invalidCounted: (productName: string) =>
    `La cantidad real de ${productName} debe ser un entero entre 0 y ${countedMax.toLocaleString("es-MX")}.`,
  saved: "Conteo guardado.",
  draftNotSaved:
    "Este navegador no permite guardar el avance: si recargas la página, se perderá.",
  totalText: (total: number) =>
    `${total} ${total === 1 ? "producto" : "productos"}`,
};
