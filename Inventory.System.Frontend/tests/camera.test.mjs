import assert from 'node:assert/strict'
import test from 'node:test'
import { cameraErrorText } from '../src/shared/utils/camera.ts'

const failure = name => Object.assign(new Error('camera'), { name })

test('without https the camera never opens, whatever the error', () => {
  assert.match(cameraErrorText(failure('NotAllowedError'), false), /https/)
})

test('each camera failure explains what to do', () => {
  assert.match(cameraErrorText(failure('NotAllowedError'), true), /permiso/)
  assert.match(cameraErrorText(failure('NotFoundError'), true), /No se encontró una cámara/)
  assert.match(cameraErrorText(failure('NotReadableError'), true), /en uso/)
  assert.match(cameraErrorText(new Error('other'), true), /Escribe el código a mano/)
})
