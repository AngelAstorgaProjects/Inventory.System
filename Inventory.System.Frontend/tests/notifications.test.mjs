import assert from 'node:assert/strict'
import test from 'node:test'
import { deletePushSubscription, getPushPublicKey, savePushSubscription } from '../src/features/notifications/notificationsApi.ts'
import { base64UrlToBytes } from '../src/features/notifications/pushNotifications.ts'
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

test('a base64url key becomes its bytes, with or without padding', () => {
  assert.deepEqual([...base64UrlToBytes('-_8')], [0xfb, 0xff])
  assert.deepEqual([...base64UrlToBytes('AQID')], [1, 2, 3])
  assert.deepEqual([...base64UrlToBytes('AQ')], [1])
})

test('a 65 byte VAPID public key keeps its length', () => {
  const key = Buffer.from([4, ...Array(64).fill(7)]).toString('base64url')
  assert.equal(base64UrlToBytes(key).length, 65)
})

test('the public key, subscribe and unsubscribe call the API', async () => {
  const calls = answer(() => new Response(null, { status: 204 }))
  const subscription = { endpoint: 'https://push.example.com/a', keys: { p256dh: 'k', auth: 'a' } }
  await savePushSubscription(subscription)
  await deletePushSubscription(subscription.endpoint)
  assert.deepEqual(calls, [
    { path: '/api/notifications/subscriptions', method: 'POST', body: JSON.stringify(subscription) },
    { path: '/api/notifications/subscriptions', method: 'DELETE', body: '{"endpoint":"https://push.example.com/a"}' },
  ])
  answer(() => Response.json({ publicKey: null }))
  assert.deepEqual(await getPushPublicKey(), { publicKey: null })
})
