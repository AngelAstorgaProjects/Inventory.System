import assert from 'node:assert/strict'
import test from 'node:test'
import { login, logout } from '../src/features/auth/authApi.ts'
import { getAccessToken, setAccessToken } from '../src/shared/api/session.ts'

const credentials = { username: 'ana', password: 'secreta' }
const session = { accessToken: 'new', userId: 1, name: 'Ana', lastName: 'Paz', role: 'Clerk' }
const answer = response => {
  const calls = []
  globalThis.fetch = async (path, init = {}) => {
    calls.push({ path, method: init.method, body: init.body })
    return response()
  }
  return calls
}

test('login sends the credentials and keeps the token', async () => {
  setAccessToken(null)
  const calls = answer(() => Response.json(session))
  assert.deepEqual(await login(credentials), session)
  assert.deepEqual(calls, [{ path: '/api/auth/login', method: 'POST', body: JSON.stringify(credentials) }])
  assert.equal(getAccessToken(), 'new')
})

for (const [status, message] of [[401, /Usuario o contraseña incorrectos/], [429, /Demasiados intentos/], [500, /No se pudo iniciar sesión/]]) {
  test(`login explains a ${status}`, async () => {
    setAccessToken(null)
    answer(() => new Response(null, { status }))
    await assert.rejects(login(credentials), { message })
    assert.equal(getAccessToken(), null)
  })
}

test('login without connection gives a readable message', async () => {
  answer(() => { throw new TypeError('fetch failed') })
  await assert.rejects(login(credentials), { message: /No se pudo iniciar sesión/ })
})

test('logout drops the token once the API confirms', async () => {
  setAccessToken('old')
  const calls = answer(() => new Response(null, { status: 204 }))
  await logout()
  assert.equal(calls[0].path, '/api/auth/logout')
  assert.equal(getAccessToken(), null)
})

test('a failed logout keeps the session, because the cookie is still valid', async () => {
  setAccessToken('old')
  answer(() => new Response(null, { status: 500 }))
  await assert.rejects(logout(), { message: /No se pudo cerrar la sesión/ })
  assert.equal(getAccessToken(), 'old')
})
