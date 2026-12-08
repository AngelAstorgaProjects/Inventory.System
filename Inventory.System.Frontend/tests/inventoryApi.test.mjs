import assert from 'node:assert/strict'
import test from 'node:test'
import { adjustStock, exportStockMovements, getStockMovement, getStockMovements, registerEntry, toMovementQuery } from '../src/features/movements/inventoryApi.ts'
import { addAdjustmentLine, addEntryLine, toAdjustmentRequest, toEntryRequest } from '../src/features/movements/form/config.ts'
import { ApiError } from '../src/shared/api/apiRequest.ts'
import { setAccessToken } from '../src/shared/api/session.ts'

const page = { items: [], page: 1, pageSize: 10, total: 0 }
const answer = response => {
  const calls = []
  globalThis.fetch = async (path, init = {}) => {
    calls.push({ path, method: init.method ?? 'GET', body: init.body })
    return response()
  }
  setAccessToken('token')
  return calls
}

test('the date range is sent as local midnights, with the last day exclusive', () => {
  const query = toMovementQuery({ page: 1, pageSize: 10, type: null, from: '2026-12-01', to: '2026-12-31' })
  assert.equal(query.from, new Date(2026, 11, 1).toISOString())
  assert.equal(query.to, new Date(2027, 0, 1).toISOString())
})

test('an open end of the range is left out', () => {
  const query = toMovementQuery({ page: 1, pageSize: 10, type: null, from: '2026-12-01' })
  assert.equal(query.to, undefined)
  assert.equal(toMovementQuery({ page: 1, pageSize: 10, type: null }).from, undefined)
})

test('getStockMovements sends the filters in the URL and leaves out empty ones', async () => {
  const calls = answer(() => Response.json(page))
  const result = await getStockMovements({ page: 2, pageSize: 10, search: 'agua', type: 'Adjustment', orderBy: 'ProductName', orderDirection: 'Ascending' })
  assert.deepEqual(result, page)
  assert.deepEqual(calls, [{ path: '/api/inventory/movements?page=2&pageSize=10&search=agua&type=Adjustment&orderBy=ProductName&orderDirection=Ascending', method: 'GET', body: undefined }])
})

test('the export sends the filters and the time zone without the page, and resolves to the file', async () => {
  const calls = answer(() => new Response('xlsx'))
  const file = await exportStockMovements({ page: 3, pageSize: 10, search: 'agua', type: 'Sale', orderBy: 'ProductName', from: '2026-12-01', to: '2026-12-31' })
  assert.equal(await file.text(), 'xlsx')
  const url = new URL(calls[0].path, 'http://localhost')
  assert.equal(url.pathname, '/api/inventory/movements/export')
  assert.deepEqual(Object.fromEntries(url.searchParams), {
    search: 'agua', type: 'Sale',
    from: new Date(2026, 11, 1).toISOString(), to: new Date(2027, 0, 1).toISOString(),
    timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone,
  })
})

test('an export that is too large shows the message of the API', async () => {
  answer(() => Response.json({ title: 'El periodo tiene demasiados movimientos.', code: 'inventory.report_too_large' }, { status: 400 }))
  await assert.rejects(exportStockMovements({ page: 1, pageSize: 10, type: null, from: '2026-12-01', to: '2026-12-31' }),
    { code: 'inventory.report_too_large', message: /demasiados movimientos/ })
})

test('getStockMovement asks for one movement by id', async () => {
  const calls = answer(() => Response.json({ id: 'abc' }))
  await getStockMovement('abc')
  assert.equal(calls[0].path, '/api/inventory/movements/abc')
})

test('entries and adjustments are posted as JSON', async () => {
  const calls = answer(() => Response.json({ ids: ['a'] }, { status: 201 }))
  const entry = { lines: [{ productId: 1, quantity: 3 }], reason: 'Compra' }
  const adjustment = { lines: [{ productId: 1, actualStock: 0 }], reason: 'Merma' }
  await registerEntry(entry)
  await adjustStock(adjustment)
  assert.deepEqual(calls, [
    { path: '/api/inventory/entries', method: 'POST', body: JSON.stringify(entry) },
    { path: '/api/inventory/adjustments', method: 'POST', body: JSON.stringify(adjustment) },
  ])
})

test('an adjustment without change keeps the API code and message', async () => {
  answer(() => Response.json({ title: 'La cantidad real de Agua es igual a las existencias registradas.', code: 'inventory.adjustment_without_change' }, { status: 409 }))
  await assert.rejects(adjustStock({ lines: [{ productId: 1, actualStock: 4 }], reason: 'Conteo' }), error =>
    error instanceof ApiError && error.status === 409 && error.code === 'inventory.adjustment_without_change' && /Agua/.test(error.message))
})

test('a 403 explains the missing permission', async () => {
  answer(() => new Response(null, { status: 403 }))
  await assert.rejects(getStockMovements({ page: 1, pageSize: 10, type: null }), { status: 403, message: /No tienes permiso/ })
})

test('a new product adds a line with one unit', () => {
  const lines = addEntryLine([], { id: 4, name: 'Agua' })
  assert.deepEqual(lines, [{ productId: 4, productName: 'Agua', quantity: 1 }])
  assert.deepEqual(addEntryLine(undefined, { id: 4, name: 'Agua' }), lines)
})

test('a product already in the entry gets one more unit instead of a second line', () => {
  const lines = [{ productId: 4, productName: 'Agua', quantity: 2 }, { productId: 5, productName: 'Pan', quantity: 1 }]
  assert.deepEqual(addEntryLine(lines, { id: 4, name: 'Agua' }), [
    { productId: 4, productName: 'Agua', quantity: 3 },
    { productId: 5, productName: 'Pan', quantity: 1 },
  ])
  assert.equal(lines[0].quantity, 2)
})

test('the quantity does not pass the API limit when scanning again', () => {
  const lines = [{ productId: 4, productName: 'Agua', quantity: 9_999_999 }]
  assert.equal(addEntryLine(lines, { id: 4, name: 'Agua' })[0].quantity, 9_999_999)
})

test('the entry request drops the product names and a blank reason', () => {
  const lines = [{ productId: 4, productName: 'Agua', quantity: 2 }]
  assert.deepEqual(toEntryRequest({ lines, reason: '  ' }), { lines: [{ productId: 4, quantity: 2 }] })
  assert.deepEqual(toEntryRequest({ lines, reason: 'Compra' }), { lines: [{ productId: 4, quantity: 2 }], reason: 'Compra' })
})

test('a product already in the adjustment keeps its line and what was typed', () => {
  const lines = addAdjustmentLine([], { id: 4, name: 'Agua', stockQuantity: 10 })
  assert.deepEqual(lines, [{ productId: 4, productName: 'Agua', recordedStock: 10 }])
  const typed = [{ ...lines[0], actualStock: 8 }]
  assert.deepEqual(addAdjustmentLine(typed, { id: 4, name: 'Agua', stockQuantity: 10 }), typed)
})

test('the adjustment request sends only the product and its actual stock, zero included', () => {
  const lines = [{ productId: 4, productName: 'Agua', recordedStock: 10, actualStock: 0 }]
  assert.deepEqual(toAdjustmentRequest({ lines, reason: 'Merma' }), { lines: [{ productId: 4, actualStock: 0 }], reason: 'Merma' })
})
