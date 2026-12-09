import assert from 'node:assert/strict'
import test from 'node:test'
import { getActiveProducts, getStockCounts, registerStockCount, resolveStockCount } from '../src/features/discrepancies/stockCountsApi.ts'
import { countError, countSummary, differenceOf, loadDraft, searchProducts, setCounted, toCountRequest } from '../src/features/discrepancies/count/config.ts'
import { isPending, statusOf, suggestedStock, toResolveRequest } from '../src/features/discrepancies/detail/config.ts'
import { setAccessToken } from '../src/shared/api/session.ts'

const answer = response => {
  const calls = []
  globalThis.fetch = async (path, init = {}) => {
    calls.push({ path, method: init.method ?? 'GET', body: init.body })
    return response(path)
  }
  setAccessToken('token')
  return calls
}
const agua = { id: 4, name: 'Agua', barcode: '750', stockQuantity: 10 }
const cafe = { id: 5, name: 'Café', barcode: '751', stockQuantity: 0 }
const pan = { id: 6, name: 'Pan', barcode: '752', stockQuantity: 3 }
const item = { productId: 4, productName: 'Agua', difference: -3, currentStock: 8, resolvedAt: null, stockMovementId: null }

test('an empty quantity is not counted, and zero is', () => {
  const draft = setCounted(setCounted({}, 4, 0), 5, 0)
  assert.equal(differenceOf(draft, agua), -10)
  assert.equal(differenceOf(draft, cafe), 0)
  assert.equal(differenceOf(draft, pan), null)
  assert.deepEqual(setCounted(draft, 4, null), { 5: 0 })
  assert.deepEqual(draft, { 4: 0, 5: 0 })
})

test('the summary and the request only include the counted products still listed', () => {
  const draft = { 4: 7, 5: 0, 99: 1 }
  assert.deepEqual(countSummary([agua, cafe, pan], draft), { counted: 2, differences: 1 })
  assert.deepEqual(toCountRequest([agua, cafe, pan], draft), {
    lines: [{ productId: 4, countedStock: 7 }, { productId: 5, countedStock: 0 }],
  })
})

test('a count with an invalid quantity is refused and names the product', () => {
  assert.equal(countError([agua, cafe, pan], { 4: 7, 5: 0 }), null)
  assert.match(countError([agua, cafe, pan], { 4: 7, 5: -5 }), /Café.*entero/)
  assert.match(countError([agua, cafe, pan], { 6: 1.5 }), /Pan.*entero/)
  assert.match(countError([agua, cafe, pan], { 6: 2_147_483_648 }), /Pan.*entero/)
  // No longer listed, so it is not sent
  assert.equal(countError([agua], { 4: 7, 99: -1 }), null)
})

test('products are searched by name without accents or by barcode', () => {
  assert.deepEqual(searchProducts([agua, cafe, pan], 'cafe'), [cafe])
  assert.deepEqual(searchProducts([agua, cafe, pan], '752'), [pan])
  assert.equal(searchProducts([agua, cafe, pan], '').length, 3)
})

test('a damaged draft is ignored', () => {
  const load = saved => {
    Object.defineProperty(globalThis, 'localStorage', { configurable: true, value: { getItem: () => saved } })
    return loadDraft(1)
  }
  assert.deepEqual(load(null), {})
  assert.deepEqual(load('{no'), {})
  assert.deepEqual(load('null'), {})
  assert.deepEqual(load('{"4":7,"5":-1,"6":"x","7":1.5}'), { 4: 7 })
})

test('getActiveProducts asks for every page and lists each product once', async () => {
  const calls = answer(path => {
    const page = Number(new URLSearchParams(path.split('?')[1]).get('page'))
    return Response.json({ items: [[agua], [agua, pan]][page - 1], page, pageSize: 100, total: 150 })
  })
  assert.deepEqual(await getActiveProducts(), [agua, pan])
  assert.equal(calls.length, 2)
  assert.match(calls[0].path, /pageSize=100&isActive=true&orderBy=Name/)
})

test('the list of counts sends its filters, false included', async () => {
  const calls = answer(() => Response.json({ items: [], page: 1, pageSize: 10, total: 0 }))
  await getStockCounts({ page: 1, pageSize: 10, hasPending: false, to: '2026-12-31' })
  assert.equal(calls[0].path, `/api/stock-counts?page=1&pageSize=10&hasPending=false&to=${encodeURIComponent(new Date(2027, 0, 1).toISOString())}`)
})

test('counts and resolutions are posted as JSON', async () => {
  const calls = answer(path => path.endsWith('resolutions') ? new Response(null, { status: 204 }) : Response.json({ id: 'a' }, { status: 201 }))
  const count = { lines: [{ productId: 4, countedStock: 7 }] }
  const resolution = { lines: [{ productId: 4, actualStock: null }], reason: 'Mal contado' }
  assert.deepEqual(await registerStockCount(count), { id: 'a' })
  await resolveStockCount('a', resolution)
  assert.deepEqual(calls, [
    { path: '/api/stock-counts', method: 'POST', body: JSON.stringify(count) },
    { path: '/api/stock-counts/a/resolutions', method: 'POST', body: JSON.stringify(resolution) },
  ])
})

test('the suggested stock applies the difference to the current stock and never goes below zero', () => {
  assert.equal(suggestedStock(item), 5)
  assert.equal(suggestedStock({ ...item, currentStock: 1 }), 0)
})

test('resolving without an adjustment sends an explicit null', () => {
  assert.deepEqual(toResolveRequest([item], { adjust: true, actualStock: { 4: 0 }, reason: 'Merma' }), {
    lines: [{ productId: 4, actualStock: 0 }], reason: 'Merma',
  })
  assert.deepEqual(toResolveRequest([item], { adjust: false, reason: 'Mal contado' }), {
    lines: [{ productId: 4, actualStock: null }], reason: 'Mal contado',
  })
})

test('the status of an item comes from its difference and its resolution', () => {
  assert.equal(isPending(item), true)
  assert.equal(isPending({ ...item, difference: 0 }), false)
  assert.equal(statusOf({ ...item, difference: 0 }).label, 'Cuadra')
  assert.equal(statusOf(item).label, 'Pendiente')
  assert.equal(statusOf({ ...item, resolvedAt: 'x' }).label, 'Resuelta sin ajuste')
  assert.equal(statusOf({ ...item, resolvedAt: 'x', stockMovementId: 'm' }).label, 'Resuelta con ajuste')
})
