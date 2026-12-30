import { isCancelledError, QueryClient } from '@tanstack/react-query'
import createClient, { type Client } from 'openapi-fetch'
import type { paths } from '../api'
import { listenForUpdates } from './updates'

export type RecoveryStatus = {
  phase: 'checking' | 'ready' | 'unavailable' | 'denied'
  proof?: string
  refreshedAt?: number
  generation?: number
  live: boolean
}

export function createRecovery(onDenied: (forbidden: boolean) => void) {
  const client = new QueryClient({ defaultOptions: {
    queries: { retry: false, networkMode: 'always', gcTime: 0, refetchOnReconnect: false, refetchOnWindowFocus: false },
    // The default online mode can silently pause a mutation and resume it later.
    // Run the request guard immediately, even when the browser reports offline.
    mutations: { retry: false, networkMode: 'always' },
  } })
  const api = createClient<paths>({
    baseUrl: location.origin, fetch: request, cache: 'no-store',
    mode: 'same-origin', credentials: 'same-origin', redirect: 'error',
  })
  let status: RecoveryStatus = { phase: 'checking', live: false }
  let publish: ((status: RecoveryStatus) => void) | undefined
  let epoch = new AbortController()
  let reading = false
  let pending = false
  let pageHidden = false
  let frozen = false
  let sessionChecked = false
  let deadline = 0
  let expiry: number | undefined
  let stopUpdates: (() => void) | undefined
  let reconnectAfter = 0

  function change(next: Partial<RecoveryStatus>) {
    status = { ...status, ...next }
    publish?.(status)
  }

  function mask(phase: 'checking' | 'unavailable' | 'denied') {
    if (status.phase === 'denied') return
    // Invalidate one-off views (evidence, release previews) which cannot be
    // refreshed by GET. Keep the editable fields outside those subtrees.
    change({ phase, live: false, proof: phase === 'denied' ? undefined : status.proof,
      generation: (status.generation ?? 0) + 1 })
    stopUpdates?.()
    stopUpdates = undefined
    epoch.abort()
    epoch = new AbortController()
    sessionChecked = false
    reading = pending = false
    void client.cancelQueries()
    client.removeQueries({ type: 'inactive' })
  }

  function deny(forbidden = false) {
    if (status.phase === 'denied') return
    mask('denied')
    window.clearTimeout(expiry)
    client.clear()
    onDenied(forbidden)
  }

  async function request(input: Request) {
    const write = input.method !== 'GET'
    // Polling observers stay mounted to preserve edits. Do not let their
    // timers or a late command callback race the session check on recovery.
    const session = !write && input.url === location.origin + '/api/v1/session'
    if (!publish || pageHidden || frozen || status.phase === 'denied'
        || (!session && !sessionChecked)
        || (write && (status.phase !== 'ready' || Date.now() >= deadline))) {
      throw new Error('Check the connection and session before continuing.')
    }
    const signal = AbortSignal.any([epoch.signal, input.signal])
    let response: Response
    try {
      response = await fetch(input, { signal: AbortSignal.any([signal, AbortSignal.timeout(8000)]) })
    } catch (error) {
      if (!signal.aborted) mask('unavailable')
      throw error
    }
    signal.throwIfAborted()
    if (response.status === 401 || response.status === 403) deny(response.status === 403)
    else if (write && (response.status === 409 || response.status === 412)) refresh()
    return response
  }

  function connect() {
    if (stopUpdates || Date.now() < reconnectAfter) return
    try {
      stopUpdates = listenForUpdates(() => {
        change({ live: true })
        refresh()
      }, refresh, () => {
        stopUpdates = undefined
        reconnectAfter = Date.now() + 3000
        change({ live: false })
        refresh()
      })
    } catch {
      // WebSocket creation can be blocked. The HTTP timer remains active.
      reconnectAfter = Date.now() + 3000
    }
  }

  function refresh() {
    if (!publish || pageHidden || frozen || status.phase === 'denied') return
    if (reading) pending = true
    else void read(epoch.signal)
  }

  async function read(signal: AbortSignal) {
    reading = true
    try {
      const { data } = await api.GET('/api/v1/session', { signal })
      if (signal.aborted) return
      if (!data?.requestToken) throw new Error('Session unavailable')
      const expires = Date.parse(data.expiresAt)
      if (!Number.isFinite(expires) || expires <= Date.now() || (deadline && expires !== deadline)) return deny()
      deadline = expires
      sessionChecked = true
      window.clearTimeout(expiry)
      expiry = window.setTimeout(() => Date.now() >= deadline ? deny() : refresh(),
        Math.min(deadline - Date.now(), 2147483647))
      // Never reveal the old view just because a session check succeeded.
      // Its active resources also need fresh authorized HTTP snapshots.
      client.removeQueries({ type: 'inactive' })
      await client.invalidateQueries({}, { throwOnError: true })
      if (signal.aborted) return
      if (Date.now() >= deadline) return deny()
      change({ phase: 'ready', proof: data.requestToken, refreshedAt: Date.now() })
      connect()
    } catch (error) {
      // Moving to a different audit page or receipt cancels the obsolete
      // observer. Recheck the new active set without reporting an outage.
      if (!signal.aborted && isCancelledError(error)) pending = true
      else if (!signal.aborted) mask('unavailable')
    } finally {
      if (!signal.aborted) {
        reading = false
        if (pending) {
          pending = false
          refresh()
        }
      }
    }
  }

  function start(report: (status: RecoveryStatus) => void) {
    publish = report
    const channel = new BroadcastChannel('operator')
    channel.onmessage = () => deny()
    // A background tab can freeze without pagehide. In the back/forward
    // cache both events can fire, so wait until both suspensions have ended.
    const hide = () => { pageHidden = true; mask('checking') }
    const freeze = () => { frozen = true; mask('checking') }
    const show = (event: PageTransitionEvent) => {
      if (!pageHidden && !event.persisted) return
      pageHidden = false
      if (!frozen) restore()
    }
    const resume = () => {
      frozen = false
      if (!pageHidden) restore()
    }
    function restore() {
      mask('checking')
      refresh()
    }
    // An offline hint masks immediately. Loopback can still be reachable,
    // so startup, polling and Check again always try the session endpoint.
    const offline = () => mask('unavailable')
    document.addEventListener('freeze', freeze)
    document.addEventListener('resume', resume)
    window.addEventListener('pagehide', hide)
    window.addEventListener('pageshow', show)
    window.addEventListener('offline', offline)
    window.addEventListener('online', refresh)
    const timer = window.setInterval(() => {
      if (!status.live || Date.now() - (status.refreshedAt ?? 0) >= 10000) refresh()
    }, 3000)
    refresh()

    return () => {
      publish = undefined
      mask('checking')
      channel.close()
      window.clearTimeout(expiry)
      window.clearInterval(timer)
      document.removeEventListener('freeze', freeze)
      document.removeEventListener('resume', resume)
      window.removeEventListener('pagehide', hide)
      window.removeEventListener('pageshow', show)
      window.removeEventListener('offline', offline)
      window.removeEventListener('online', refresh)
    }
  }

  return { api, client, start, refresh, deny }
}

export const validId = /^[a-f\d]{8}-(?:[a-f\d]{4}-){3}[a-f\d]{12}$/i

// A known receipt is a lookup key only. Do not follow an arbitrary status URL
// or resubmit a command to recover its outcome. A missing receipt is an
// empty result so that one bad bookmark cannot take the console offline.
export async function recoverRun(api: Client<paths>, receipt: string, signal: AbortSignal) {
  if (!validId.test(receipt)) return null
  const { data, response } = await api.GET('/api/v1/receipts/{id}', { params: { path: { id: receipt } }, signal })
  if (response.status === 404) return null
  if (!data || data.operationId.toLowerCase() !== receipt.toLowerCase() || !validId.test(data.runId))
    throw new Error('Receipt unavailable')
  const run = await api.GET('/api/v1/runs/{id}', { params: { path: { id: data.runId } }, signal })
  if (run.response.status === 404) return null
  if (!run.data || run.data.id !== data.runId) throw new Error('Run unavailable')
  return run.data
}
