import assert from 'node:assert/strict'
import { readFile } from 'node:fs/promises'
import test from 'node:test'
import vm from 'node:vm'
import { withBuildFiles } from '../buildFiles.ts'

const origin = 'https://shop.test'
const source = await readFile(new URL('../public/sw.js', import.meta.url), 'utf8')

// Runs sw.js with a fake browser. network answers fetch; cached is what the worker saved at install.
function startWorker(code, network, cached = {}) {
  const listeners = {}
  const stores = new Map([['app-old', {}], ['other', {}]])
  const self = {
    location: new URL(origin), addEventListener: (name, listener) => { listeners[name] = listener },
    clients: { claim: async () => {} }, registration: {},
  }
  const caches = {
    open: async name => {
      if (!stores.has(name)) stores.set(name, {})
      return { addAll: async requests => { for (const r of requests) stores.get(name)[new URL(r.url ?? r, origin).pathname] = true } }
    },
    keys: async () => [...stores.keys()],
    delete: async name => stores.delete(name),
    match: async key => cached[new URL(key.url ?? key, origin).pathname],
  }
  class Request { constructor(url) { this.url = new URL(url, origin).href } }
  vm.runInNewContext(code, { self, caches, fetch: network, URL, Request, Response, Promise, setTimeout: fn => setTimeout(fn, 5), clearTimeout })
  return {
    listeners, stores,
    // undefined when the worker leaves the request to the browser
    request: (path, { mode = 'cors', method = 'GET' } = {}) => {
      let answer
      listeners.fetch({ request: { url: new URL(path, origin).href, mode, method }, respondWith: response => { answer = response } })
      return answer
    },
    run: async name => { let work; listeners[name]({ waitUntil: promise => { work = promise } }); await work },
  }
}

const built = withBuildFiles(source, { version: 'v2', files: ['/', '/assets/index-1.js', '/assets/zxing-2.js'] })
const page = new Response('cached page')
const online = async () => new Response('from network')

test('the build fails when sw.js has no place for its files', () => {
  assert.throws(() => withBuildFiles('nothing here', { version: 'v2', files: [] }), /BUILD/)
})

test('installing saves every built file, and activating removes only the old caches of the app', async () => {
  const worker = startWorker(built, online)
  await worker.run('install')
  assert.deepEqual(Object.keys(worker.stores.get('app-v2')), ['/', '/assets/index-1.js', '/assets/zxing-2.js'])
  await worker.run('activate')
  assert.deepEqual([...worker.stores.keys()], ['other', 'app-v2'])
})

test('a page comes from the network while there is one, so an update is never hidden', async () => {
  const response = await startWorker(built, online, { '/': page }).request('/ventas', { mode: 'navigate' })
  assert.equal(await response.text(), 'from network')
})

test('without an answer, with a slow one or with a server error, the page is the saved one', async () => {
  for (const network of [async () => { throw new TypeError('offline') }, () => new Promise(() => {}), async () => new Response('', { status: 503 })]) {
    const response = await startWorker(built, network, { '/': page }).request('/ventas', { mode: 'navigate' })
    assert.equal(response, page)
  }
})

test('the built files come from the cache', async () => {
  const script = new Response('script')
  const network = async () => { throw new TypeError('offline') }
  assert.equal(await startWorker(built, network, { '/assets/zxing-2.js': script }).request('/assets/zxing-2.js'), script)
})

test('the API, other sites, other methods and unknown files are left to the browser', () => {
  const worker = startWorker(built, online, { '/': page })
  assert.equal(worker.request('/api/products'), undefined)
  assert.equal(worker.request('/api/report', { mode: 'navigate' }), undefined)
  assert.equal(worker.request('https://other.test/'), undefined)
  assert.equal(worker.request('/', { mode: 'navigate', method: 'POST' }), undefined)
  assert.equal(worker.request('/assets/index-9.js'), undefined)
})

test('in development nothing is intercepted', () => {
  const worker = startWorker(source, online)
  assert.equal(worker.request('/', { mode: 'navigate' }), undefined)
})
