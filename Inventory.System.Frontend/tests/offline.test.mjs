import assert from 'node:assert/strict'
import test from 'node:test'
import { canUseOffline, unreachable, withTimeout } from '../src/features/offline/connection.ts'
import { ApiError } from '../src/shared/api/apiRequest.ts'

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
