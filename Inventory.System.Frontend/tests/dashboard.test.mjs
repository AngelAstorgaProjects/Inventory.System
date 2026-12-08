import assert from 'node:assert/strict'
import test from 'node:test'
import { getDashboardSummary } from '../src/features/dashboard/dashboardApi.ts'
import { setAccessToken } from '../src/shared/api/session.ts'

test('the summary is requested with the time zone of the browser', async () => {
  const summary = { days: [], products: { totalCount: 0, activeCount: 0, lowStockCount: 0 }, lowStockMax: 5, lowStockProducts: [] }
  let requested
  globalThis.fetch = async path => {
    requested = new URL(path, 'http://localhost')
    return Response.json(summary)
  }
  setAccessToken('token')

  assert.deepEqual(await getDashboardSummary(), summary)
  assert.equal(requested.pathname, '/api/dashboard')
  assert.deepEqual(Object.fromEntries(requested.searchParams), {
    timeZone: Intl.DateTimeFormat().resolvedOptions().timeZone,
  })
})
