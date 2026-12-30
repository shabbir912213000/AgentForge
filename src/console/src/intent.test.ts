import { expect, test } from 'vitest'
import { intentKey } from './intent'

test('a dropped response preserves the key across reloads until a receipt is saved', () => {
  const keys = new Map<string, string>()
  const storage = { getItem: (s: string) => keys.get(s) ?? null,
    setItem: (s: string, v: string) => { keys.set(s, v) } }
  const key = intentKey(storage, 'start')
  expect(intentKey(storage, 'start')).toBe(key)
  expect(intentKey(storage, 'resume')).not.toBe(key)
  keys.delete('start')
  expect(intentKey(storage, 'start')).not.toBe(key)
})
