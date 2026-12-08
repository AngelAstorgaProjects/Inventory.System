export function StockText({ stock }: { stock: number }) {
  // Sales made offline took more than the stock: an entry or an adjustment must fix it
  if (stock < 0) return <span className="out-of-stock">Por revisar ({stock})</span>;
  return stock === 0
    ? <span className="out-of-stock">Sin existencias</span>
    : <span className="stock">{stock} <span>uds.</span></span>;
}
