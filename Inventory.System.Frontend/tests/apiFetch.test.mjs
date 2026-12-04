import assert from 'node:assert/strict'
import test from 'node:test'
import { apiFetch } from '../src/shared/api/apiFetch.ts'
import { refresh, setAccessToken, setSessionLostHandler } from '../src/shared/api/session.ts'

const session = { accessToken: 'new', userId: 1, name: 'Ana', lastName: 'Paz', role: 'Clerk' }

// Fake API: protected paths accept only the new token; each refresh call takes the next status.
function fakeApi(...refreshStatuses) {
  const calls = { refresh: 0, tokens: [], csrf: null, lost: 0 }
  globalThis.fetch = async (path, init = {}) => {
    const headers = new Headers(init.headers)
    if (path === '/api/auth/refresh') {
      calls.csrf = headers.get('X-CSRF-Protection')
      const status = refreshStatuses[calls.refresh++] ?? 200
      return status === 200 ? Response.json(session) : new Response(null, { status })
    }
    calls.tokens.push(headers.get('Authorization'))
    return new Response(null, { status: headers.get('Authorization') === 'Bearer new' ? 200 : 401 })
  }
  setAccessToken('old')
  setSessionLostHandler(() => calls.lost++)
  return calls
}

test('several 401 share one refresh and every request is retried', async () => {
  const calls = fakeApi()
  const responses = await Promise.all([apiFetch('/api/a'), apiFetch('/api/b'), apiFetch('/api/c')])
  assert.deepEqual(responses.map(response => response.status), [200, 200, 200])
  assert.equal(calls.refresh, 1)
  assert.ok(calls.csrf)
  assert.equal(calls.tokens.filter(token => token === 'Bearer new').length, 3)
})

test('a login 401 is returned without refreshing', async () => {
  const calls = fakeApi()
  const response = await apiFetch('/api/auth/login', { method: 'POST' })
  assert.equal(response.status, 401)
  assert.equal(calls.refresh, 0)
})

test('a rejected refresh is retried once, for the tab that lost the rotation', async () => {
  const calls = fakeApi(401, 200)
  assert.equal((await apiFetch('/api/a')).status, 200)
  assert.equal(calls.refresh, 2)
  assert.equal(calls.lost, 0)
})

test('two rejections end the session and drop the token', async () => {
  const calls = fakeApi(401, 401)
  assert.equal((await apiFetch('/api/a')).status, 401)
  assert.equal(calls.refresh, 2)
  assert.equal(calls.lost, 1)
  // The next request must not carry the old token.
  calls.tokens.length = 0
  await apiFetch('/api/auth/login')
  assert.deepEqual(calls.tokens, [null])
})

for (const status of [429, 500]) {
  test(`a ${status} on refresh fails the request but keeps the session`, async () => {
    const calls = fakeApi(status)
    await assert.rejects(apiFetch('/api/a'), { status })
    assert.equal(calls.lost, 0)
    assert.deepEqual(await refresh(), session)
  })
}
