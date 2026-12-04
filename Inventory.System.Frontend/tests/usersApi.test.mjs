import assert from 'node:assert/strict'
import test from 'node:test'
import { createUser, getUser, getUsers, setUserStatus, updateUser } from '../src/features/users/usersApi.ts'
import { toUpdateRequest } from '../src/features/users/form/config.ts'
import { ApiError } from '../src/shared/api/apiRequest.ts'
import { setAccessToken } from '../src/shared/api/session.ts'

const page = { items: [], page: 1, pageSize: 10, total: 0 }
const user = { username: 'ana', name: 'Ana', lastName: 'López', email: 'ana@tienda.mx', role: 'Clerk' }
const answer = response => {
  const calls = []
  globalThis.fetch = async (path, init = {}) => {
    calls.push({ path, method: init.method ?? 'GET', body: init.body })
    return response()
  }
  setAccessToken('token')
  return calls
}

test('getUsers sends search, role and status in the URL and leaves out empty filters', async () => {
  const calls = answer(() => Response.json(page))
  const result = await getUsers({ page: 1, pageSize: 10, search: 'ana', role: 'Clerk', isActive: null, orderBy: 'Email', orderDirection: 'Descending' })
  assert.deepEqual(result, page)
  assert.deepEqual(calls, [{ path: '/api/users?page=1&pageSize=10&search=ana&role=Clerk&orderBy=Email&orderDirection=Descending', method: 'GET', body: undefined }])
})

test('getUser asks for one user by id', async () => {
  const calls = answer(() => Response.json({ id: 4, ...user }))
  await getUser(4)
  assert.equal(calls[0].path, '/api/users/4')
})

test('create, update and status send JSON with their method', async () => {
  const calls = answer(() => new Response(null, { status: 204 }))
  await updateUser(4, user)
  await setUserStatus(4, false)
  assert.deepEqual(calls, [
    { path: '/api/users/4', method: 'PUT', body: JSON.stringify(user) },
    { path: '/api/users/4/status', method: 'PATCH', body: '{"isActive":false}' },
  ])
})

test('a duplicated email keeps the API code so the form can mark the field', async () => {
  answer(() => Response.json({ title: 'El correo ya está registrado.', code: 'user.email_already_exists' }, { status: 409 }))
  await assert.rejects(createUser({ ...user, password: 'Secreta123' }), error =>
    error instanceof ApiError && error.status === 409 && error.code === 'user.email_already_exists')
})

test('a 403 explains the missing permission', async () => {
  answer(() => new Response(null, { status: 403 }))
  await assert.rejects(getUsers({ page: 1, pageSize: 10, role: null, isActive: null }), { status: 403, message: /No tienes permiso/ })
})

test('an empty password on edit is not sent, so the API keeps the current one', () => {
  assert.deepEqual(toUpdateRequest({ ...user, password: '' }), user)
  assert.deepEqual(toUpdateRequest({ ...user, password: undefined }), user)
  assert.equal('password' in toUpdateRequest({ ...user, password: '' }), false)
})

test('a new password on edit is sent', () => {
  assert.deepEqual(toUpdateRequest({ ...user, password: 'OtraClave123' }), { ...user, password: 'OtraClave123' })
})
