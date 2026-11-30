import { Input } from "antd";
import { useEffect, useRef } from "react";
import type { ChangeEvent } from "react";
import { debounce } from "../../utils/debounce";

type SearchFieldProps = {
  useDebounce: boolean;
  callback: (value: string) => void;
  value?: string;
  placeholder?: string;
};

export function SearchField({
  useDebounce,
  callback,
  value,
  placeholder = "Buscar...",
}: SearchFieldProps) {
  const latestCallback = useRef(callback);
  useEffect(() => {
    latestCallback.current = callback;
  }, [callback]);
  const debouncedSearch = useRef<ReturnType<typeof debounce<[string]>> | null>(
    null,
  );
  useEffect(() => {
    const run = debounce((text: string) => latestCallback.current(text), 300);
    debouncedSearch.current = run;
    return () => {
      run.cancel();
      debouncedSearch.current = null;
    };
  }, []);
  useEffect(
    () => () => debouncedSearch.current?.cancel(),
    [useDebounce, value],
  );

  return (
    <Input.Search
      className="product-search"
      aria-label={placeholder}
      placeholder={placeholder}
      value={value}
      allowClear
      onChange={(e: ChangeEvent<HTMLInputElement>) => {
        if (useDebounce) {
          debouncedSearch.current?.(e.target.value);
        } else {
          callback(e.target.value);
        }
      }}
    />
  );
}
