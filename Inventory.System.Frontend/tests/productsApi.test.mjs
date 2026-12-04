import assert from 'node:assert/strict'
import test from 'node:test'
import { createProduct, getProducts, setProductStatus, updateProduct } from '../src/features/products/productsApi.ts'
import { ApiError, toQueryString } from '../src/shared/api/apiRequest.ts'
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

test('the query string leaves out empty filters', () => {
  assert.equal(
    toQueryString({ page: 2, pageSize: 10, search: '', isActive: null, orderBy: undefined, orderDirection: 'Descending' }),
    '?page=2&pageSize=10&orderDirection=Descending',
  )
  assert.equal(toQueryString({ isActive: false }), '?isActive=false')
  assert.equal(toQueryString({}), '')
})

test('the query string escapes the search text', () => {
  assert.equal(toQueryString({ search: '50% & más' }), '?search=50%25+%26+m%C3%A1s')
})

test('getProducts sends the filters in the URL and returns the page', async () => {
  const calls = answer(() => Response.json(page))
  const result = await getProducts({ page: 1, pageSize: 10, search: 'agua', isActive: true })
  assert.deepEqual(result, page)
  assert.deepEqual(calls, [{ path: '/api/products?page=1&pageSize=10&search=agua&isActive=true', method: 'GET', body: undefined }])
})

test('create, update and status send JSON with their method', async () => {
  const calls = answer(() => new Response(null, { status: 204 }))
  const product = { name: 'Agua', unitPrice: 10, barcode: '123' }
  await updateProduct(4, product)
  await setProductStatus(4, false)
  assert.deepEqual(calls, [
    { path: '/api/products/4', method: 'PUT', body: JSON.stringify(product) },
    { path: '/api/products/4/status', method: 'PATCH', body: '{"isActive":false}' },
  ])
})

test('a business error keeps the API message and code', async () => {
  answer(() => Response.json({ title: 'El código de barras ya existe.', code: 'product.barcode_already_exists' }, { status: 409 }))
  await assert.rejects(createProduct({ name: 'Agua', unitPrice: 10, barcode: '123' }), error =>
    error instanceof ApiError && error.status === 409 && error.code === 'product.barcode_already_exists'
      && error.message === 'El código de barras ya existe.')
})

test('a validation error does not show the English title of the API', async () => {
  answer(() => Response.json({ title: 'One or more validation errors occurred.', errors: {} }, { status: 400 }))
  await assert.rejects(createProduct({ name: '', unitPrice: 10, barcode: '123' }), { status: 400, message: /Revisa los datos/ })
})

test('a 403 without body explains the missing permission', async () => {
  answer(() => new Response(null, { status: 403 }))
  await assert.rejects(setProductStatus(4, false), { status: 403, message: /No tienes permiso/ })
})

test('a server error shows the generic message of the API', async () => {
  answer(() => Response.json({ title: 'Ocurrió un error inesperado.', traceId: 'x' }, { status: 500 }))
  await assert.rejects(getProducts({ page: 1, pageSize: 10, isActive: null }), { status: 500, message: 'Ocurrió un error inesperado.' })
})

test('no connection becomes a readable ApiError', async () => {
  answer(() => { throw new TypeError('fetch failed') })
  await assert.rejects(getProducts({ page: 1, pageSize: 10, isActive: null }), { status: 0, message: /No se pudo conectar/ })
})

test('a cancelled request rejects with the abort, not as a connection error', async () => {
  const controller = new AbortController()
  answer(() => { throw new DOMException('aborted', 'AbortError') })
  controller.abort()
  await assert.rejects(getProducts({ page: 1, pageSize: 10, isActive: null }, controller.signal), { name: 'AbortError' })
})
