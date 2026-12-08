import assert from 'node:assert/strict'
import test from 'node:test'
import { canUseOffline, unreachable, withTimeout } from '../src/features/offline/connection.ts'
import {
  availableProducts, blocksClosing, blocksLogout, chargeSale, failureOf, offlineSaleError, sendPending, toPendingSale,
} from '../src/features/offline/offlineSales.ts'
import { registerOfflineSale } from '../src/features/sales/salesApi.ts'
import { ApiError } from '../src/shared/api/apiRequest.ts'
import { setAccessToken } from '../src/shared/api/session.ts'

const hour = 60 * 60 * 1000

// --- Connection ---

test('only a request without an answer, or a gateway error, means there is no connection', () => {
  assert.equal(unreachable(new TypeError('Failed to fetch')), true)
  for (const status of [0, 502, 503, 504]) assert.equal(unreachable(new ApiError('x', status)), true, String(status))
  for (const status of [400, 401, 409, 429, 500]) assert.equal(unreachable(new ApiError('x', status)), false, String(status))
})

test('a request that never answers counts as no connection', async () => {
  await assert.rejects(withTimeout(new Promise(() => {}), 5), error => unreachable(error) && error.status === 0)
  assert.equal(await withTimeout(Promise.resolve('ok'), 1000), 'ok')
  await assert.rejects(withTimeout(Promise.reject(new ApiError('x', 409)), 1000), { status: 409 })
})

test('the remembered user can work offline for 12 hours since the last contact with the server', () => {
  const remembered = { user: { id: 1 }, lastContactAt: 100 * hour }
  assert.equal(canUseOffline(remembered, 112 * hour), true)
  assert.equal(canUseOffline(remembered, 112 * hour + 1), false)
  // The clock was moved back: there is no way to know how long it has been
  assert.equal(canUseOffline(remembered, 99 * hour), false)
  assert.equal(canUseOffline(undefined, 0), false)
})

// --- Queue ---

const water = { id: 4, name: 'Agua', unitPrice: 10, stockQuantity: 5, barcode: '750', isActive: true }
const bread = { id: 5, name: 'Pan', unitPrice: 3, stockQuantity: 2, barcode: '751', isActive: true }
const ana = { id: 1, isAdmin: false }
const admin = { id: 9, isAdmin: true }
const sale = (id, sellerUserId = 1, quantity = 1) => ({
  id, sellerUserId, sellerName: 'Ana Ruiz', cashShiftId: 'shift', soldAt: `2026-12-08T10:00:0${id}.000Z`, amountReceived: 50,
  items: [{ productId: 4, productName: 'Agua', quantity, unitPrice: 10 }],
})

// The part of the device database that the queue uses
function memoryDb(pending, products = [water, bread]) {
  return {
    pending: structuredClone(pending), products: structuredClone(products),
    async getPending() { return [...this.pending] },
    async setPendingError(id, error, rejected) { Object.assign(this.pending.find(s => s.id === id), { error, rejected }) },
    async confirmPending({ id, items }) {
      this.pending = this.pending.filter(s => s.id !== id)
      for (const item of items) this.products.find(p => p.id === item.productId).stockQuantity -= item.quantity
    },
  }
}

test('the stock to sell is the one of the catalog without the pending sales', () => {
  const left = availableProducts([water, bread], [sale('1', 1, 3), sale('2', 1, 1)])
  assert.deepEqual(left.map(product => product.stockQuantity), [1, 2])
  assert.equal(water.stockQuantity, 5)
})

test('each answer says if the queue stops, goes on, or the sale will never be accepted', () => {
  const of = (status, code) => failureOf(new ApiError('x', status, code))
  for (const status of [0, 401, 408, 429, 502, 503, 504]) assert.equal(of(status), 'stop', String(status))
  assert.equal(failureOf(new TypeError('Failed to fetch')), 'stop')
  assert.equal(of(400), 'rejected')
  assert.equal(of(404, 'product.not_found'), 'rejected')
  assert.equal(of(409, 'sale.id_already_used'), 'rejected')
  // An API without the endpoint, or an error of its own: the sale is fine, so it can never be discarded
  assert.equal(of(404), 'failed')
  assert.equal(of(405), 'failed')
  assert.equal(of(500), 'failed')
})

test('a user sends only their sales, in order, and an administrator sends all', async () => {
  const sent = []
  const send = async ({ id }) => { sent.push(id) }
  const db = memoryDb([sale('1'), sale('2', 7), sale('3')])
  await sendPending(db, ana, send)
  assert.deepEqual(sent.splice(0), ['1', '3'])
  assert.deepEqual(db.pending.map(s => s.id), ['2'])
  await sendPending(db, admin, send)
  assert.deepEqual(sent, ['2'])
})

test('a sale leaves the queue only after the server has it, and takes its units from the catalog', async () => {
  const db = memoryDb([sale('1', 1, 3)])
  await sendPending(db, ana, async () => {
    assert.equal(db.pending.length, 1)
    assert.equal(db.products[0].stockQuantity, 5)
  })
  assert.equal(db.pending.length, 0)
  assert.equal(db.products[0].stockQuantity, 2)
})

test('a sale the server refuses stays with its error and does not hold the others', async () => {
  const db = memoryDb([sale('1'), sale('2'), sale('3')])
  const answers = { 1: new ApiError('Ya se registró con otros datos.', 409, 'sale.id_already_used'), 2: new ApiError('Error.', 500) }
  await sendPending(db, ana, async ({ id }) => { if (answers[id]) throw answers[id] })
  assert.deepEqual(db.pending.map(s => [s.id, s.error, s.rejected]), [['1', 'Ya se registró con otros datos.', true], ['2', 'Error.', false]])
})

test('without a connection the queue stops and nothing changes', async () => {
  const db = memoryDb([sale('1'), sale('2')])
  let calls = 0
  await assert.rejects(sendPending(db, ana, async () => { calls++; throw new ApiError('x', 0) }), { status: 0 })
  assert.equal(calls, 1)
  assert.deepEqual(db.pending, [sale('1'), sale('2')])
})

test('only the fields of the API are sent', async () => {
  const calls = []
  globalThis.fetch = async (path, init) => { calls.push([path, init.method, JSON.parse(init.body)]); return Response.json({ id: '1' }, { status: 201 }) }
  setAccessToken('token')
  await registerOfflineSale({ ...sale('1'), error: 'x', rejected: false })
  assert.deepEqual(calls, [['/api/sales/offline', 'POST', {
    id: '1', cashShiftId: 'shift', sellerUserId: 1, soldAt: '2026-12-08T10:00:01.000Z', amountReceived: 50,
    items: [{ productId: 4, quantity: 1, unitPrice: 10 }],
  }]])
})

// --- Charging ---

const shift = { id: 'shift', openedAt: '2026-12-08T08:00:00.000Z' }
const line = (product, quantity) =>
  ({ productId: product.id, productName: product.name, unitPrice: product.unitPrice, stockQuantity: product.stockQuantity, quantity })

// How the sale ends with each answer of the server, and which steps it took
async function charge({ offline = false, answer, save }) {
  const steps = []
  const run = async (name, work) => { steps.push(name); return work?.() }
  const result = await chargeSale({ offline, online: () => run('online', answer), saveOffline: () => run('save', save) }).catch(error => ({ error }))
  return { result, steps }
}

test('a sale the server answers is registered and never saved as pending', async () => {
  const registered = { id: '1', saleNumber: 'V-00000001' }
  assert.deepEqual(await charge({ answer: () => registered }), { result: { kind: 'registered', sale: registered }, steps: ['online'] })
})

test('a sale without an answer is saved as pending', async () => {
  const { result, steps } = await charge({ answer: () => { throw new ApiError('x', 0) } })
  assert.deepEqual([result, steps], [{ kind: 'pending' }, ['online', 'save']])
})

test('a sale the server refuses is not saved', async () => {
  for (const status of [400, 401, 409, 429, 500]) {
    const { result, steps } = await charge({ answer: () => { throw new ApiError('x', status) } })
    assert.deepEqual([result.error.status, steps], [status, ['online']])
  }
})

test('when it is known that there is no connection the sale is saved at once', async () => {
  assert.deepEqual((await charge({ offline: true })).steps, ['save'])
})

test('a sale the device could not save is never shown as charged', async () => {
  const { result } = await charge({ offline: true, save: () => { throw new Error('disk full') } })
  assert.equal(result.error.message, 'disk full')
})

test('without a connection the sale needs a known shift and the stock of this device', () => {
  assert.match(offlineSaleError([line(water, 1)], null, [water]), /turno/)
  assert.match(offlineSaleError([line(water, 1)], shift, [bread]), /Agua/)
  assert.match(offlineSaleError([line(water, 6)], shift, [water]), /Agua: quedan 5/)
  assert.match(offlineSaleError([line(water, 1)], shift, [{ ...water, stockQuantity: -2 }]), /quedan 0/)
  assert.equal(offlineSaleError([line(water, 5), line(bread, 2)], shift, [water, bread]), null)
})

test('the pending sale keeps its id, seller, shift, time and the price that was charged', () => {
  const user = { id: 1, name: 'Ana', lastName: 'Ruiz', role: 'Clerk' }
  assert.deepEqual(toPendingSale('sale-1', [line(water, 2)], 50, shift, user, new Date('2026-12-08T10:00:00Z')), {
    id: 'sale-1', sellerUserId: 1, sellerName: 'Ana Ruiz', cashShiftId: 'shift', soldAt: '2026-12-08T10:00:00.000Z', amountReceived: 50,
    items: [{ productId: 4, productName: 'Agua', quantity: 2, unitPrice: 10 }],
  })
})

test('only the sales the user can still send keep them signed in, so somebody else can come to fix the others', () => {
  assert.equal(blocksLogout([sale('1')], 1), true)
  assert.equal(blocksLogout([sale('1', 7)], 1), false)
  assert.equal(blocksLogout([{ ...sale('1'), error: 'x' }], 1), false)
})

test('any pending sale of the shift keeps it open, whoever made it', () => {
  assert.equal(blocksClosing([sale('1', 7)], 'shift'), true)
  assert.equal(blocksClosing([{ ...sale('1'), error: 'x', rejected: true }], 'shift'), true)
  assert.equal(blocksClosing([sale('1')], 'other'), false)
})
