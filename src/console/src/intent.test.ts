import { expect, test } from 'vitest'
import { finishIntent, intentKey } from './intent'

function savedIntents() {
  const keys = new Map<string, string>()
  return {
    getItem: (s: string) => keys.get(s) ?? null,
    setItem: (s: string, v: string) => { keys.set(s, v) },
    removeItem: (s: string) => { keys.delete(s) },
  }
}

test('a dropped response preserves the key across reloads until a receipt is saved', () => {
  const storage = savedIntents()
  const key = intentKey(storage, 'start', { action: 'new', pending: null })
  const resume = intentKey(storage, 'resume')
  expect(resume).not.toBe(key)
  expect(intentKey(storage, 'start', { action: 'retry', pending: key })).toBe(key)
  expect(finishIntent(storage, 'start', key)).toBe(true)
  expect(intentKey(storage, 'start', { action: 'new', pending: null })).not.toBe(key)
  expect(intentKey(storage, 'resume')).toBe(resume)
})

test('a deliberate new start survives a late receipt and stale choices in another tab', () => {
  const storage = savedIntents()
  const old = intentKey(storage, 'start', { action: 'new', pending: null })
  const next = intentKey(storage, 'start', { action: 'new', pending: old })
  expect(next).not.toBe(old)
  expect(finishIntent(storage, 'start', old)).toBe(false)
  expect(() => intentKey(storage, 'start', { action: 'new', pending: null })).toThrow(/saved start changed/)
  expect(() => intentKey(storage, 'start', { action: 'retry', pending: old })).toThrow(/saved start changed/)
  expect(storage.getItem('start')).toBe(next)
  finishIntent(storage, 'start', next)
  expect(() => intentKey(storage, 'start', { action: 'retry', pending: next })).toThrow(/saved start changed/)
  expect(storage.getItem('start')).toBeNull()
})
