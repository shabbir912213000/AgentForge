export function intentKey(storage: Pick<Storage, 'getItem' | 'setItem'>, scope: string) {
  const previous = storage.getItem(scope)
  if (previous) return previous
  const key = crypto.randomUUID()
  storage.setItem(scope, key)
  return key
}
