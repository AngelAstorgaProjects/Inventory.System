export function StockText({ stock }: { stock: number }) {
  return stock === 0
    ? <span className="out-of-stock">Sin existencias</span>
    : <span className="stock">{stock} <span>uds.</span></span>;
}
