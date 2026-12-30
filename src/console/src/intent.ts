export type StartIntent =
  | { action: 'retry', pending: string }
  | { action: 'new', pending: string | null }

export function intentKey(storage: Pick<Storage, 'getItem' | 'setItem'>, scope: string, start?: StartIntent) {
  const previous = storage.getItem(scope)
  // A stale tab must not turn a retry into a new run or replace an unseen request.
  if (start && start.pending !== previous) throw new Error('The saved start changed. Review recent activity.')
  if (previous && start?.action !== 'new') return previous
  const key = crypto.randomUUID()
  storage.setItem(scope, key)
  return key
}

export function finishIntent(storage: Pick<Storage, 'getItem' | 'removeItem'>, scope: string, key: string) {
  if (storage.getItem(scope) !== key) return false
  storage.removeItem(scope)
  return true
}
