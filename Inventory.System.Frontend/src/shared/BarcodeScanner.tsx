import { useState } from 'react'
import { Alert, Button, Form, Input, Modal, Select } from 'antd'
import { BarcodeOutlined } from '@ant-design/icons'
import type { Product } from '../features/products/product'

export function BarcodeScanner({ products, onScan }: { products: Product[]; onScan: (code: string) => void }) {
  const [open, setOpen] = useState(false)
  const [sample, setSample] = useState(products.find(product => product.barcode)?.barcode)

  function scan(code: string) {
    onScan(code.trim())
    setOpen(false)
  }

  return <>
    <Button icon={<BarcodeOutlined />} onClick={() => setOpen(true)}>Escanear código</Button>
    <Modal title="Escáner de código de barras" open={open} onCancel={() => setOpen(false)} footer={null} destroyOnHidden>
      <Alert type="info" showIcon title="Simulación sin cámara" description="Selecciona un producto de ejemplo o escribe un código para simular la lectura. No se solicita acceso a la cámara." />
      <div className="scanner-preview" aria-hidden="true"><BarcodeOutlined /><span>LECTOR DE DEMOSTRACIÓN</span></div>
      <label className="field-label" htmlFor="barcode-sample">Producto de ejemplo</label>
      <Select id="barcode-sample" className="full-width" value={sample} onChange={(value: string) => setSample(value)} options={products.filter(product => product.barcode).map(product => ({ value: product.barcode!, label: product.name }))} />
      <Button className="scanner-simulate" block type="primary" disabled={!sample} onClick={() => sample && scan(sample)}>Simular lectura</Button>
      <Form layout="vertical" onFinish={(values: { code: string }) => scan(values.code)}>
        <Form.Item label="O escribe un código" name="code" rules={[{ required: true, message: 'Escribe un código.' }, { pattern: /^\d{8,14}$/, message: 'Usa de 8 a 14 dígitos.' }]}><Input inputMode="numeric" placeholder="Ej. 7501000000001" /></Form.Item>
        <Button block htmlType="submit">Leer código ingresado</Button>
      </Form>
    </Modal>
  </>
}
