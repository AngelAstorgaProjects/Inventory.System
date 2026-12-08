import assert from 'node:assert/strict'
import test from 'node:test'
import { getSale, getSales, registerSale } from '../src/features/sales/salesApi.ts'
import {
  addSaleLine, changeOf, exceedsStock, lineSubtotal, refreshLines, removeSaleLine, saleError, saleText, saleTotal, setLineQuantity, toSaleRequest,
} from '../src/features/sales/register/config.ts'
import { ApiError } from '../src/shared/api/apiRequest.ts'
import { setAccessToken } from '../src/shared/api/session.ts'

const answer = response => {
  const calls = []
  globalThis.fetch = async (path, init = {}) => {
    calls.push({ path, method: init.method ?? 'GET', body: init.body })
    return response()
  }
  setAccessToken('token')
  return calls
}

const water = { id: 4, name: 'Agua', unitPrice: 0.1, stockQuantity: 3, barcode: '750', isActive: true }
const bread = { id: 5, name: 'Pan', unitPrice: 0.2, stockQuantity: 10, barcode: '751', isActive: true }

// --- Building the sale ---

test('a new product adds a line with one unit and its price and stock', () => {
  assert.deepEqual(addSaleLine([], water), [{ productId: 4, productName: 'Agua', unitPrice: 0.1, stockQuantity: 3, quantity: 1 }])
})

test('a product already in the sale gets one more unit instead of a second line', () => {
  const lines = addSaleLine(addSaleLine([], water), bread)
  const again = addSaleLine(lines, water)
  assert.deepEqual(again.map(line => [line.productId, line.quantity]), [[4, 2], [5, 1]])
  assert.equal(lines[0].quantity, 1)
})

test('quantities can be set and lines removed', () => {
  const lines = addSaleLine(addSaleLine([], water), bread)
  assert.equal(setLineQuantity(lines, 5, 7)[1].quantity, 7)
  assert.deepEqual(removeSaleLine(lines, 4).map(line => line.productId), [5])
})

test('a quantity above the known stock is flagged', () => {
  const [line] = setLineQuantity(addSaleLine([], water), 4, 4)
  assert.equal(exceedsStock(line), true)
  assert.equal(exceedsStock({ ...line, quantity: 3 }), false)
})

test('a negative stock is shown as nothing left to sell', () => {
  assert.equal(saleText.overStock(-2), 'Solo hay 0 uds. registradas.')
  assert.equal(saleText.overStock(3), 'Solo hay 3 uds. registradas.')
})

// --- Total and change in cents ---

test('the total is exact even when floating point sums are not', () => {
  // 0.1 + 0.2 is 0.30000000000000004 in floating point
  const lines = addSaleLine(addSaleLine([], water), bread)
  assert.equal(saleTotal(lines), 0.3)
  assert.equal(lineSubtotal({ ...lines[0], unitPrice: 19.99, quantity: 3 }), 59.97)
  assert.equal(saleTotal([]), 0)
})

test('the change is received minus total, and null while it does not cover it', () => {
  assert.equal(changeOf(0.3, 0.5), 0.2)
  assert.equal(changeOf(10, 10), 0)
  assert.equal(changeOf(10, 9.99), null)
})

test('the sale is checked with the same rules as the API', () => {
  const lines = addSaleLine([], { ...water, unitPrice: 10 })
  assert.match(saleError([], 10), /al menos un producto/)
  assert.match(saleError(lines, null), /importe recibido/)
  assert.match(saleError(lines, 9.99), /no cubre/)
  assert.match(saleError(lines, 10.005), /dos decimales/)
  assert.match(saleError(lines, -1), /entre/)
  assert.match(saleError(setLineQuantity(lines, 4, 0), 10), /entero/)
  assert.equal(saleError(lines, 10), null)
})

test('the request sends quantities and the shown total, never prices', () => {
  const lines = setLineQuantity(addSaleLine(addSaleLine([], water), bread), 5, 2)
  assert.deepEqual(toSaleRequest('sale-1', lines, 1), { id: 'sale-1', items: [{ productId: 4, quantity: 1 }, { productId: 5, quantity: 2 }], expectedTotal: 0.5, amountReceived: 1 })
})

test('refreshing keeps quantities and takes the current price and stock', () => {
  const lines = setLineQuantity(addSaleLine([], water), 4, 2)
  assert.deepEqual(refreshLines(lines, [{ ...water, unitPrice: 0.15, stockQuantity: 1 }]),
    [{ productId: 4, productName: 'Agua', unitPrice: 0.15, stockQuantity: 1, quantity: 2 }])
})

// --- API calls ---

test('registerSale posts the sale as JSON', async () => {
  const calls = answer(() => Response.json({ id: 'a', saleNumber: 'V-00000001', total: 1, amountReceived: 1, change: 0 }, { status: 201 }))
  const request = { id: 'sale-1', items: [{ productId: 4, quantity: 1 }], expectedTotal: 1, amountReceived: 1 }
  const sale = await registerSale(request)
  assert.equal(sale.saleNumber, 'V-00000001')
  assert.deepEqual(calls, [{ path: '/api/sales', method: 'POST', body: JSON.stringify(request) }])
})

test('a changed total keeps the API code so the screen can reload the prices', async () => {
  answer(() => Response.json({ title: 'El precio de un producto cambió.', code: 'sale.total_changed' }, { status: 409 }))
  await assert.rejects(registerSale({ items: [], expectedTotal: 0, amountReceived: 0 }), error =>
    error instanceof ApiError && error.status === 409 && error.code === 'sale.total_changed')
})

test('getSales sends the filters and the days as instants, with the last day exclusive', async () => {
  const calls = answer(() => Response.json({ items: [], page: 1, pageSize: 10, total: 0 }))
  await getSales({ page: 1, pageSize: 10, search: 'V-01', userId: 3, from: '2026-12-01', to: '2026-12-31', orderBy: 'Total', orderDirection: 'Descending' })
  const from = encodeURIComponent(new Date(2026, 11, 1).toISOString())
  const to = encodeURIComponent(new Date(2027, 0, 1).toISOString())
  assert.equal(calls[0].path, `/api/sales?page=1&pageSize=10&search=V-01&userId=3&orderBy=Total&orderDirection=Descending&from=${from}&to=${to}`)
})

test('getSales leaves out an empty user', async () => {
  const calls = answer(() => Response.json({ items: [], page: 1, pageSize: 10, total: 0 }))
  await getSales({ page: 1, pageSize: 10, userId: null })
  assert.equal(calls[0].path, '/api/sales?page=1&pageSize=10')
})

test('getSale asks for one sale by id, and a clerk gets the permission message', async () => {
  const calls = answer(() => Response.json({ id: 'abc' }))
  await getSale('abc')
  assert.equal(calls[0].path, '/api/sales/abc')
  answer(() => new Response(null, { status: 403 }))
  await assert.rejects(getSale('abc'), { status: 403, message: /No tienes permiso/ })
})
