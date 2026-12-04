import { Input } from 'antd'
import { SearchOutlined } from '@ant-design/icons'
import type { ChangeEvent } from 'react'

export { NoResults } from './ui/atoms/NoResults'
export { PageHeading } from './ui/atoms/PageHeading'
export { Title } from './ui/atoms/Title'
export { Subtitle } from './ui/atoms/Subtitle'
export { IsActiveStatusText as StatusText } from './ui/atoms/StatusText'

export function SearchField({ value, onChange, onSubmit, placeholder = 'Buscar…' }: { value: string; onChange: (value: string) => void; onSubmit?: () => void; placeholder?: string }) {
  return <Input className="product-search" aria-label={placeholder} prefix={<SearchOutlined />} placeholder={placeholder} allowClear value={value} onChange={(event: ChangeEvent<HTMLInputElement>) => onChange(event.target.value)} onPressEnter={onSubmit} />
}
