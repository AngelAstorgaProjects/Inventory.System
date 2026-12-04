import { useEffect, useState } from "react";

// The value once it stops changing for `delay` ms, e.g. a search typed letter by letter. The first value is immediate.
export function useDebouncedValue<T>(value: T, delay = 300) {
  const [debounced, setDebounced] = useState(value);

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delay);
    return () => clearTimeout(timer);
  }, [value, delay]);

  return debounced;
}
