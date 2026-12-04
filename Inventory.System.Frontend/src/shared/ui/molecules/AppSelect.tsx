import { Select } from 'antd'
import { Alert } from 'antd'

type AppSelectProps<T extends string | number> = {
  options: { label: string; value: T }[]
  value: T | null
  error?: boolean
  errorMessage?: string
  placeholder?: string
  ariaLabel?: string
  onChange: (value: T) => void
}

export function AppSelect<T extends string | number>({
  options,
  value,
  onChange,
  error,
  errorMessage,
  placeholder = "Seleccionar...",
  ariaLabel,
}: AppSelectProps<T>) {
  
  if (error) {
    return (
      <Alert
        title={errorMessage || "Error"}
        type="error"
        showIcon
      />
    );
  }

  return <Select<T> aria-label={ariaLabel} placeholder={placeholder} options={options} value={value} onChange={onChange} />
}