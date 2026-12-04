import { Input } from "antd";
import { useEffect, useRef, useState } from "react";
import type { ChangeEvent } from "react";
import { debounce } from "../../utils/debounce";

type SearchFieldProps = {
  callback: (value: string) => void;
  // Search set from outside (e.g. a scanned barcode): replaces what is typed
  value?: string;
  placeholder?: string;
};

// Typing waits 300 ms before searching; clearing or a new outside value searches at once.
export function SearchField({ callback, value, placeholder = "Buscar..." }: SearchFieldProps) {
  const [text, setText] = useState(value ?? "");
  const [outsideValue, setOutsideValue] = useState(value);
  if (value !== outsideValue) {
    setOutsideValue(value);
    setText(value ?? "");
  }

  const latestCallback = useRef(callback);
  useEffect(() => {
    latestCallback.current = callback;
  }, [callback]);

  const debouncedSearch = useRef<ReturnType<typeof debounce<[string]>> | null>(null);
  useEffect(() => {
    const run = debounce((search: string) => latestCallback.current(search), 300);
    debouncedSearch.current = run;
    return () => {
      run.cancel();
      debouncedSearch.current = null;
    };
  }, []);

  // An outside value already searched: drop any typing still waiting
  useEffect(() => () => debouncedSearch.current?.cancel(), [value]);

  return (
    <Input.Search
      className="product-search"
      aria-label={placeholder}
      placeholder={placeholder}
      value={text}
      allowClear
      onChange={(event: ChangeEvent<HTMLInputElement>) => {
        setText(event.target.value);
        debouncedSearch.current?.(event.target.value);
      }}
    />
  );
}
