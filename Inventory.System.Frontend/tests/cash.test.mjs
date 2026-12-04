import assert from 'node:assert/strict'
import test from 'node:test'
import { closeCashShift, getCashCut, getCashShift, getCashShifts, getOpenCashShift, openCashShift } from '../src/features/cash/cashApi.ts'
import { cashFormRules, closingPreview } from '../src/features/cash/form/config.ts'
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

// --- Closing preview ---

test('the expected cash is the opening balance plus the cash sales', () => {
  assert.equal(closingPreview(100, 250.5, 0).expectedCash, 350.5)
})

test('counted equal to expected is balanced, even when floating point sums are inexact', () => {
  // 0.1 + 0.2 is 0.30000000000000004 in floating point
  assert.deepEqual(closingPreview(0.1, 0.2, 0.3), { expectedCash: 0.3, difference: 0, result: 'Balanced' })
})

test('less cash than expected is a shortage, more is a surplus', () => {
  assert.deepEqual(closingPreview(100, 50, 140.5), { expectedCash: 150, difference: -9.5, result: 'Shortage' })
  assert.deepEqual(closingPreview(100, 50, 150.01), { expectedCash: 150, difference: 0.01, result: 'Surplus' })
})

test('a shift without sales expects the opening balance', () => {
  assert.equal(closingPreview(80, 0, 80).result, 'Balanced')
})

test('amounts with more than two decimals are rejected, as in the API', async () => {
  const decimals = cashFormRules.countedCash.find(rule => rule.validator).validator
  await assert.rejects(decimals({}, 10.005))
  await decimals({}, 0.29)
  await decimals({}, 0)
})

// --- API calls ---

test('getOpenCashShift answers null when the API says there is no open shift', async () => {
  answer(() => Response.json({ title: 'No hay un turno de caja abierto.', code: 'cash.no_open_shift' }, { status: 404 }))
  assert.equal(await getOpenCashShift(), null)
})

test('getOpenCashShift keeps any other error', async () => {
  answer(() => Response.json({ title: 'x' }, { status: 500 }))
  await assert.rejects(getOpenCashShift(), error => error instanceof ApiError && error.status === 500)
})

test('getOpenCashShift returns the open shift', async () => {
  const calls = answer(() => Response.json({ id: 'abc' }))
  assert.deepEqual(await getOpenCashShift(), { id: 'abc' })
  assert.equal(calls[0].path, '/api/cash/shifts/open')
})

test('opening and closing are posted as JSON', async () => {
  const calls = answer(() => Response.json({ id: 'a' }, { status: 201 }))
  await openCashShift({ openingBalance: 0 })
  await closeCashShift('abc', { countedCash: 12.5 })
  assert.deepEqual(calls, [
    { path: '/api/cash/shifts', method: 'POST', body: '{"openingBalance":0}' },
    { path: '/api/cash/shifts/abc/closing', method: 'POST', body: '{"countedCash":12.5}' },
  ])
})

test('getCashShifts sends status and the opening days as instants, with the last day exclusive', async () => {
  const calls = answer(() => Response.json({ items: [], page: 1, pageSize: 10, total: 0 }))
  await getCashShifts({ page: 1, pageSize: 10, status: 'Closed', from: '2026-12-01', to: '2026-12-31' })
  const from = encodeURIComponent(new Date(2026, 11, 1).toISOString())
  const to = encodeURIComponent(new Date(2027, 0, 1).toISOString())
  assert.equal(calls[0].path, `/api/cash/shifts?page=1&pageSize=10&status=Closed&from=${from}&to=${to}`)
})

test('getCashShifts leaves out an empty status', async () => {
  const calls = answer(() => Response.json({ items: [], page: 1, pageSize: 10, total: 0 }))
  await getCashShifts({ page: 1, pageSize: 10, status: null })
  assert.equal(calls[0].path, '/api/cash/shifts?page=1&pageSize=10')
})

test('getCashShift asks for one shift by id', async () => {
  const calls = answer(() => Response.json({ id: 'abc' }))
  await getCashShift('abc')
  assert.equal(calls[0].path, '/api/cash/shifts/abc')
})

test('getCashCut asks for a shift or for a period, never both', async () => {
  const calls = answer(() => Response.json({ products: [], total: 0 }))
  await getCashCut({ shiftId: 'abc' })
  await getCashCut({ from: '2026-12-04', to: '2026-12-04' })
  const from = encodeURIComponent(new Date(2026, 11, 4).toISOString())
  const to = encodeURIComponent(new Date(2026, 11, 5).toISOString())
  assert.deepEqual(calls.map(call => call.path), ['/api/cash/cut?shiftId=abc', `/api/cash/cut?from=${from}&to=${to}`])
})
