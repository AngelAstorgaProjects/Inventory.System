import assert from 'node:assert/strict'
import test from 'node:test'
import { createReportSchedule, getReportSchedules, setReportScheduleStatus, updateReportSchedule } from '../src/features/reports/reportSchedulesApi.ts'
import { nextRunText } from '../src/features/reports/nextRun.ts'
import { ApiError } from '../src/shared/api/apiRequest.ts'
import { setAccessToken } from '../src/shared/api/session.ts'

const { timeZone } = Intl.DateTimeFormat().resolvedOptions()
const schedule = {
  id: 'a1', frequency: 'Daily', timeZone: 'America/Mexico_City', isActive: true,
  nextRunAt: '2026-12-09T06:00:00+00:00', lastFailedAt: null, lastError: null,
}
const answer = response => {
  const calls = []
  globalThis.fetch = async (path, init = {}) => {
    calls.push({ path, method: init.method ?? 'GET', body: init.body })
    return response()
  }
  setAccessToken('token')
  return calls
}

test('the list is returned as a single page', async () => {
  const calls = answer(() => Response.json([schedule]))
  assert.deepEqual(await getReportSchedules({ page: 1, pageSize: 10 }), { items: [schedule], page: 1, pageSize: 10, total: 1 })
  assert.deepEqual(calls, [{ path: '/api/report-schedules', method: 'GET', body: undefined }])
})

test('create and update send the frequency and the browser time zone', async () => {
  const calls = answer(() => Response.json({ id: 'a1' }, { status: 201 }))
  await createReportSchedule('Weekly')
  await updateReportSchedule('a1', 'Monthly')
  assert.deepEqual(calls, [
    { path: '/api/report-schedules', method: 'POST', body: JSON.stringify({ frequency: 'Weekly', timeZone }) },
    { path: '/api/report-schedules/a1', method: 'PUT', body: JSON.stringify({ frequency: 'Monthly', timeZone }) },
  ])
})

test('status sends only isActive', async () => {
  const calls = answer(() => new Response(null, { status: 204 }))
  await setReportScheduleStatus('a1', false)
  assert.deepEqual(calls, [{ path: '/api/report-schedules/a1/status', method: 'PATCH', body: '{"isActive":false}' }])
})

test('a frequency in use keeps the API code so the form can mark the field', async () => {
  answer(() => Response.json({ title: 'Ya existe una programación con esa frecuencia.', code: 'report_schedule.frequency_already_exists' }, { status: 409 }))
  await assert.rejects(createReportSchedule('Daily'), error =>
    error instanceof ApiError && error.code === 'report_schedule.frequency_already_exists')
})

test('the next run shows the local day of the schedule, and a dash when it is inactive', () => {
  assert.equal(nextRunText(schedule), '09/12/2026')
  // The same instant is still the day before in Tijuana
  assert.equal(nextRunText({ ...schedule, timeZone: 'America/Tijuana' }), '08/12/2026')
  assert.equal(nextRunText({ ...schedule, isActive: false }), '—')
})
