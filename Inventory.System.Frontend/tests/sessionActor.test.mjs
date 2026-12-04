import assert from 'node:assert/strict'
import test from 'node:test'
import { createDemoState, executeCommandAs } from '../src/data/inventory-model.ts'

const actor = role => ({ id: -1, name: 'Ana Paz', email: '', role, active: true })

test('a signed-in user acts without being saved into the demo users', () => {
  const state = createDemoState()
  const next = executeCommandAs(state, { type: 'openCash', openingBalance: 100 }, actor('Administrador'))
  assert.equal(next.cashShifts.find(shift => !shift.closing).openedBy, 'Ana Paz')
  assert.deepEqual(next.users, state.users)
})

test('the signed-in role limits what the demo allows', () => {
  const state = createDemoState()
  assert.throws(() => executeCommandAs(state, { type: 'toggleProduct', id: state.products[0].id }, actor('Vendedor')), /Administrador/)
})
