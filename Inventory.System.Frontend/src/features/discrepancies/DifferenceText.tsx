// Difference between the counted units and the ones in the system; null means not counted yet
export function DifferenceText({ difference }: { difference: number | null }) {
  if (difference === null) return <span className="muted">Sin contar</span>;
  if (difference === 0) return <strong className="positive">Cuadra</strong>;
  const units = Math.abs(difference);
  const verb = difference < 0 ? (units === 1 ? "Falta" : "Faltan") : units === 1 ? "Sobra" : "Sobran";
  return (
    <strong className={difference < 0 ? "negative" : "out-of-stock"}>
      {verb} {units}
    </strong>
  );
}
