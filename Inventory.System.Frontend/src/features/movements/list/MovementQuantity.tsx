export function MovementQuantity({ quantity }: { quantity: number }) {
  return (
    <strong className={quantity > 0 ? "positive" : "negative"}>
      {quantity > 0 ? "+" : ""}
      {quantity}
    </strong>
  );
}
