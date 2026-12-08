import assert from 'node:assert/strict'
import test from 'node:test'
import { listenToScans } from '../src/features/sales/scan/saleScans.ts'
import { readServerEvents } from '../src/shared/api/serverEvents.ts'
import { setAccessToken } from '../src/shared/api/session.ts'

const bytes = text => new TextEncoder().encode(text)
const event = (name, data = '') => `event: ${name}\ndata: ${data}\n\n`
const times = { retryMs: 1, maxRetryMs: 8, silenceMs: 5000 }

const stream = (...chunks) => new ReadableStream({
  start(controller) {
    chunks.forEach(chunk => controller.enqueue(chunk))
    controller.close()
  },
})

async function readAll(body) {
  const events = []
  for await (const item of readServerEvents(body)) events.push(item)
  return events
}

// Each answer is a function of the request. After the last one the screen closes
const serve = (...answers) => {
  const calls = []
  const screen = new AbortController()
  globalThis.fetch = async (path, init = {}) => {
    calls.push({ path, token: new Headers(init.headers).get('Authorization') })
    const next = answers.shift()
    if (next) return next(init)
    screen.abort()
    throw new TypeError('closed')
  }
  setAccessToken('token')
  return { calls, signal: screen.signal }
}

const lines = (...events) => () => new Response(stream(bytes(events.join(''))))
const fails = () => { throw new TypeError('fetch failed') }

// --- Reading the events ---

for (const [name, newLine] of [['\n', '\n'], ['\r\n', '\r\n']]) {
  test(`an event split in several chunks is read once (${name})`, async () => {
    const text = event('scan', 'ñ750').replaceAll('\n', newLine)
    assert.deepEqual(await readAll(stream(...[...bytes(text)].map(byte => Uint8Array.of(byte)))), [{ event: 'scan', data: 'ñ750' }])
  })
}

test('several events in one chunk are read in order, and one cut by the end is dropped', async () => {
  const events = await readAll(stream(bytes(event('ready') + event('scan', '750') + 'event: scan\ndata: 75')))
  assert.deepEqual(events, [{ event: 'ready', data: '' }, { event: 'scan', data: '750' }])
})

// --- Listening from the sale ---

test('only scan events reach the sale', async () => {
  const { signal } = serve(lines(event('ready'), event('ping'), event('scan', '750')))
  const scans = []
  await listenToScans(code => scans.push(code), signal, times)
  assert.deepEqual(scans, ['750'])
})

test('a closed connection opens again', async () => {
  const { signal, calls } = serve(lines(event('ready'), event('scan', '750')), lines(event('ready'), event('scan', '751')))
  const scans = []
  await listenToScans(code => scans.push(code), signal, times)
  assert.deepEqual(scans, ['750', '751'])
  assert.deepEqual(calls[0], { path: '/api/sales/scans', token: 'Bearer token' })
})

test('a silent connection is cancelled and opened again', async () => {
  // As a real fetch: cancelling the request breaks the body
  const silent = init => new Response(new ReadableStream({
    start: controller => init.signal.addEventListener('abort', () => controller.error(init.signal.reason)),
  }))
  const { signal } = serve(silent, lines(event('scan', '750')))
  const scans = []
  await listenToScans(code => scans.push(code), signal, { ...times, silenceMs: 20 })
  assert.deepEqual(scans, ['750'])
})

test('failures wait longer each time and ready resets the wait', async t => {
  const waits = []
  const realSetTimeout = globalThis.setTimeout
  t.mock.method(globalThis, 'setTimeout', (work, ms) => {
    if (ms !== times.silenceMs) waits.push(ms)
    return realSetTimeout(work, ms === times.silenceMs ? ms : 0)
  })
  const { signal } = serve(fails, fails, fails, fails, fails, lines(event('ready')))
  await listenToScans(() => {}, signal, times)
  assert.deepEqual(waits, [1, 2, 4, 8, 8, 1])
})

test('an expired token is renewed once', async () => {
  const { signal, calls } = serve(
    () => new Response(null, { status: 401 }),
    () => Response.json({ accessToken: 'new' }),
    lines(event('ready'), event('scan', '750')),
  )
  const scans = []
  await listenToScans(code => scans.push(code), signal, times)
  assert.deepEqual(scans, ['750'])
  assert.equal(calls.filter(call => call.path === '/api/auth/refresh').length, 1)
  assert.equal(calls[2].token, 'Bearer new')
})

test('a lost session stops listening', async () => {
  const denied = () => new Response(null, { status: 401 })
  // The request, the renewal and its second try
  const { signal, calls } = serve(denied, denied, denied)
  await listenToScans(() => {}, signal, times)
  assert.equal(calls.length, 3)
  assert.equal(signal.aborted, false)
})

test('a user without permission stops listening', async () => {
  const { signal, calls } = serve(() => new Response(null, { status: 403 }))
  await listenToScans(() => {}, signal, times)
  assert.equal(calls.length, 1)
})

test('leaving the screen cancels the open connection and any wait', async () => {
  for (const answer of [
    init => new Response(new ReadableStream({
      start: controller => init.signal.addEventListener('abort', () => controller.error(init.signal.reason)),
    })),
    fails,
  ]) {
    const { calls } = serve(answer)
    const screen = new AbortController()
    const listening = listenToScans(() => {}, screen.signal, { ...times, retryMs: 60_000, maxRetryMs: 60_000 })
    setTimeout(() => screen.abort(), 20)
    await listening
    assert.equal(calls.length, 1)
  }
})
