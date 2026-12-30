import { MutationObserver, onlineManager, QueryObserver } from '@tanstack/react-query'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { createRecovery, recoverRun, type RecoveryStatus } from './recovery'

const origin = 'http://localhost:5080'
const operationId = '00000000-0000-0000-0000-000000000001'
const runId = '00000000-0000-0000-0000-000000000002'
const tick = (ms = 0) => vi.advanceTimersByTimeAsync(ms)
const notify = (revision: number) => JSON.stringify({ type: 1, target: 'Invalidate', arguments: [{ revision }] }) + '\x1e'

class Socket {
  static current: Socket
  url: URL
  constructor(url: URL) { this.url = url; Socket.current = this }
  send = vi.fn()
  close = vi.fn()
  onopen!: () => void
  onclose!: () => void
  onmessage!: (event: { data: string }) => void
  message(data: string) { this.onmessage({ data }) }
}

const http = vi.fn<(input: Request) => Promise<Response>>()
const denied = vi.fn()
let recovery: ReturnType<typeof createRecovery>
let stop: () => void
let status: RecoveryStatus
let expiresAt: string

beforeEach(() => {
  vi.useFakeTimers()
  vi.stubGlobal('fetch', http)
  vi.stubGlobal('location', { origin })
  vi.stubGlobal('navigator', { onLine: true })
  vi.stubGlobal('WebSocket', Socket)
  vi.stubGlobal('document', new EventTarget())
  vi.stubGlobal('window', Object.assign(new EventTarget(), { setTimeout, clearTimeout, setInterval, clearInterval }))
  expiresAt = new Date(Date.now() + 60000).toISOString()
  http.mockImplementation(async () => Response.json({ requestToken: 'proof', expiresAt }))
  recovery = createRecovery(denied)
  stop = recovery.start(next => { status = next })
})

afterEach(() => {
  stop()
  recovery.client.clear()
  onlineManager.setOnline(true)
  vi.useRealTimers()
  vi.unstubAllGlobals()
  vi.clearAllMocks()
})

test('only authenticated GET snapshots populate views after handshake, gaps and reconnect', async () => {
  await tick()
  const socket = Socket.current
  expect(socket.url.href).toBe('ws://localhost:5080/api/v1/updates')
  socket.onopen()
  expect(socket.send).toHaveBeenCalledWith('{"protocol":"json","version":1}\x1e')
  const snapshot = vi.fn(async () => 'server data')
  const unsubscribe = new QueryObserver(recovery.client, { queryKey: ['home'], queryFn: snapshot }).subscribe(() => {})
  socket.message('{}\x1e')
  await tick()
  expect(status).toMatchObject({ phase: 'ready', live: true })
  expect(snapshot).toHaveBeenCalledTimes(2)
  socket.message(notify(1) + notify(1))
  await tick()
  socket.message(notify(7))
  await tick()
  expect(snapshot).toHaveBeenCalledTimes(4)
  expect(recovery.client.getQueryData(['home'])).toBe('server data')
  socket.onclose()
  await tick()
  expect(status).toMatchObject({ phase: 'ready', live: false })
  expect(snapshot).toHaveBeenCalledTimes(5)
  await tick(3000)
  expect(snapshot).toHaveBeenCalledTimes(6)
  expect(Socket.current).not.toBe(socket)
  Socket.current.message('{}\x1e')
  await tick()
  expect(snapshot).toHaveBeenCalledTimes(7)
  expect(http.mock.calls.every(([r]) => r.method === 'GET' && r.url === origin + '/api/v1/session'
    && r.cache === 'no-store' && r.credentials === 'same-origin')).toBe(true)
  unsubscribe()
})

test('keepalives cannot certify access and malformed messages fall back to HTTP', async () => {
  await tick()
  const socket = Socket.current
  socket.message('{}\x1e{"type":6}\x1e')
  await tick(10000)
  expect(socket.send).toHaveBeenCalledWith('{"type":6}\x1e')
  socket.message('{"type":1,"target":"Invalidate","arguments":[{"revision":"bad"}]}\x1e')
  await tick()
  expect(socket.close).toHaveBeenCalledOnce()
  expect(status).toMatchObject({ phase: 'ready', live: false })
  http.mockRejectedValueOnce(new TypeError())
  await tick(3000)
  expect(status.phase).toBe('unavailable')
  await tick(3000)
  expect(status.phase).toBe('ready')
})

test.each(['navigation', 'freeze', 'both'])('a restored tab stays masked through the session and active snapshots after %s', async cause => {
  await tick()
  const read = vi.fn(async () => 'cached')
  const unsubscribe = new QueryObserver(recovery.client, { queryKey: ['inbox'], queryFn: read }).subscribe(() => {})
  await tick()
  let finish!: (result: string) => void
  read.mockImplementationOnce(() => new Promise(resolve => { finish = resolve }))
  document.dispatchEvent(new Event('visibilitychange'))
  expect(status.phase).toBe('ready')
  if (cause !== 'freeze') window.dispatchEvent(new Event('pagehide'))
  if (cause !== 'navigation') document.dispatchEvent(new Event('freeze'))
  expect(status.phase).toBe('checking')
  const previous = http.mock.calls.length
  await tick(6000)
  expect(http).toHaveBeenCalledTimes(previous)
  if (cause !== 'navigation') document.dispatchEvent(new Event('resume'))
  if (cause === 'both') {
    await tick()
    expect(http).toHaveBeenCalledTimes(previous)
  }
  if (cause !== 'freeze') window.dispatchEvent(Object.assign(new Event('pageshow'), { persisted: true }))
  await tick()
  expect(status.phase).toBe('checking')
  expect(http).toHaveBeenCalledTimes(previous + 1)
  await expect(recovery.api.DELETE('/api/v1/session', {
    params: { header: { 'X-AgentForge': 'proof' } },
  })).rejects.toThrow('Check the connection')
  finish('authorized')
  await tick()
  expect(status.phase).toBe('ready')
  expect(recovery.client.getQueryData(['inbox'])).toBe('authorized')
  unsubscribe()
})

test('a late check cannot reopen a disconnected view and a failed resource check keeps it hidden', async () => {
  await tick()
  const snapshot = vi.fn(async () => 'data')
  const unsubscribe = new QueryObserver(recovery.client, { queryKey: ['home'], queryFn: snapshot }).subscribe(() => {})
  await tick()
  let finish!: (response: Response) => void
  http.mockImplementationOnce(() => new Promise(resolve => { finish = resolve }))
  recovery.refresh()
  window.dispatchEvent(new Event('offline'))
  finish(Response.json({ requestToken: 'old proof', expiresAt }))
  await tick()
  expect(status.phase).toBe('unavailable')
  snapshot.mockRejectedValueOnce(new Error('snapshot unavailable'))
  window.dispatchEvent(new Event('online'))
  await tick()
  expect(status.phase).toBe('unavailable')
  await tick(3000)
  expect(status.phase).toBe('ready')
  unsubscribe()
})

test('changing audit pages during invalidation rechecks the active page without masking', async () => {
  await tick()
  // Cancelling an in-flight initial load rejects with CancelledError. A
  // previously loaded page can instead fall back to its prior snapshot.
  const snapshot = vi.fn(() => new Promise<string>(() => {}))
  const first = new QueryObserver(recovery.client, {
    queryKey: ['activity', 1], queryFn: ({ signal }) => {
      signal.throwIfAborted()
      return snapshot()
    },
  })
  const leave = first.subscribe(() => {})
  recovery.refresh()
  await tick()
  expect(snapshot).toHaveBeenCalledOnce()
  leave()
  const next = vi.fn(async () => 'page two')
  const stopReading = new QueryObserver(recovery.client, { queryKey: ['activity', 2], queryFn: next }).subscribe(() => {})
  await tick()
  expect(status.phase).toBe('ready')
  expect(status.generation).toBeUndefined()
  expect(next).toHaveBeenCalledTimes(2)
  expect(recovery.client.getQueryData(['activity', 1])).toBeUndefined()
  expect(recovery.client.getQueryData(['activity', 2])).toBe('page two')
  stopReading()
})

test.each([401, 403])('HTTP %i on an active resource purges both caches and ends polling', async code => {
  await tick()
  recovery.client.setQueryData(['home'], 'private')
  recovery.client.getMutationCache().build(recovery.client, { mutationKey: ['decision'] })
  http.mockResolvedValueOnce(new Response('{}', { status: code }))
  await recovery.api.GET('/api/v1/installation').catch(() => {})
  expect(status.phase).toBe('denied')
  expect(status.proof).toBeUndefined()
  expect(denied).toHaveBeenCalledOnce()
  expect(denied).toHaveBeenCalledWith(code === 403)
  expect(recovery.client.getQueryCache().getAll()).toHaveLength(0)
  expect(recovery.client.getMutationCache().getAll()).toHaveLength(0)
  const count = http.mock.calls.length
  await tick(12000)
  expect(http).toHaveBeenCalledTimes(count)
})

test('local expiry hides the console even without HTTP', async () => {
  await tick()
  window.dispatchEvent(new Event('pagehide'))
  await tick(60001)
  expect(status.phase).toBe('denied')
  expect(denied).toHaveBeenCalledOnce()
})

test('offline hints allow loopback probes on startup, polling and manual retry while failures stay masked', async () => {
  await tick()
  stop()
  http.mockClear()
  vi.stubGlobal('navigator', { onLine: false })
  onlineManager.setOnline(false)
  recovery = createRecovery(denied)
  stop = recovery.start(next => { status = next })
  await tick()
  expect(http).toHaveBeenCalledOnce()
  expect(status.phase).toBe('ready')
  window.dispatchEvent(new Event('offline'))
  expect(status.phase).toBe('unavailable')
  http.mockRejectedValueOnce(new TypeError('Network unreachable'))
  await tick(3000)
  expect(http).toHaveBeenCalledTimes(2)
  expect(status.phase).toBe('unavailable')
  recovery.refresh()
  await tick()
  expect(status.phase).toBe('ready')
  expect(http).toHaveBeenCalledTimes(3)
  expect(http.mock.calls.every(([r]) => r.method === 'GET' && r.url === origin + '/api/v1/session')).toBe(true)
  await recovery.api.DELETE('/api/v1/session', { params: { header: { 'X-AgentForge': 'proof' } } })
  expect(http.mock.calls.at(-1)?.[0].method).toBe('DELETE')
})

test('a restored offline tab blocks resource polling and commands until the session is checked', async () => {
  await tick()
  window.dispatchEvent(new Event('pagehide'))
  vi.stubGlobal('navigator', { onLine: false })
  let finish!: (result: Response) => void
  http.mockImplementationOnce(() => new Promise(resolve => { finish = resolve }))
  window.dispatchEvent(Object.assign(new Event('pageshow'), { persisted: true }))
  expect(status.phase).toBe('checking')
  await tick()
  await expect(recovery.api.GET('/api/v1/administration/settings')).rejects.toThrow('Check the connection')
  await expect(recovery.api.DELETE('/api/v1/session', {
    params: { header: { 'X-AgentForge': 'proof' } },
  })).rejects.toThrow('Check the connection')
  expect(http.mock.calls.every(([r]) => r.method === 'GET' && r.url === origin + '/api/v1/session')).toBe(true)
  finish(Response.json({ requestToken: 'fresh', expiresAt }))
  await tick()
  expect(status).toMatchObject({ phase: 'ready', proof: 'fresh' })
})

test('an earlier response cannot restore a denied resource or a release preview', async () => {
  await tick()
  let finish!: (result: Response) => void
  http.mockImplementationOnce(() => new Promise(resolve => { finish = resolve }))
  const preview = new MutationObserver(recovery.client, {
    mutationFn: () => recovery.api.GET('/api/v1/administration/gateway/controls', {
      params: { query: { preview: 'installation' } },
    }),
  })
  const result = preview.mutate()
  await tick()
  http.mockResolvedValueOnce(new Response('{}', { status: 403 }))
  await recovery.api.GET('/api/v1/administration/settings')
  finish(Response.json({ previewToken: 'expired' }))
  await expect(result).rejects.toThrow()
  await tick()
  expect(status.phase).toBe('denied')
  expect(recovery.client.getQueryCache().getAll()).toHaveLength(0)
  expect(recovery.client.getMutationCache().getAll()).toHaveLength(0)
})

test('a live socket cannot keep a view open after HTTP fails', async () => {
  await tick()
  const socket = Socket.current
  socket.message('{}\x1e')
  await tick()
  expect(status.live).toBe(true)
  const lastSuccess = status.refreshedAt
  http.mockResolvedValueOnce(new Response('{}', { status: 503 }))
  await tick(12000)
  expect(status).toMatchObject({ phase: 'unavailable', live: false, refreshedAt: lastSuccess })
  expect(socket.close).toHaveBeenCalledOnce()
  socket.message(notify(2))
  expect(status.phase).toBe('unavailable')
  await tick(3000)
  expect(status.phase).toBe('ready')
})

test.each(['resume', 'decision', 'control', 'read'])('a lost %s response permits only GETs on reconnection', async action => {
  await tick()
  const header = { 'X-AgentForge': 'proof', 'Idempotency-Key': 'intent' }
  const command = new MutationObserver(recovery.client, {
    mutationFn: async () => {
      if (action === 'decision') await recovery.api.POST('/api/v1/administration/gateway/permissions', {
        params: { header }, body: { runId, choice: 'Once', expectedRevision: 'v1', deferCompletion: false,
          selected: [{ requestId: operationId, expectedEvent: 'pending' }] },
      })
      else if (action === 'control') await recovery.api.POST('/api/v1/administration/gateway/controls', {
        params: { header }, body: { action: 'Pause', target: 'installation', expectedRevision: 'v1', previewToken: null },
      })
      else if (action === 'read') await recovery.api.POST('/api/v1/administration/gateway/reads', {
        params: { header: { 'X-AgentForge': 'proof' } }, body: { runId, attemptId: operationId, projectId: 'storefront',
          readerId: 'analyzer', operation: 'Repository', resourceId: 'r1' },
      })
      else await recovery.api.POST('/api/v1/runs/{id}/resume', {
        params: { path: { id: runId }, header }, body: { expectedRevision: 1 },
      })
    },
  })
  http.mockRejectedValueOnce(new TypeError('Response lost'))
  await expect(command.mutate()).rejects.toThrow('Response lost')
  expect(status.phase).toBe('unavailable')
  window.dispatchEvent(new Event('online'))
  await tick(15000)
  expect(status.phase).toBe('ready')
  expect(http.mock.calls.filter(([request]) => request.method !== 'GET')).toHaveLength(1)
})

test('an offline mutation fails immediately and a stale submission refreshes without replay', async () => {
  await tick()
  const command = new MutationObserver(recovery.client, {
    mutationFn: () => recovery.api.POST('/api/v1/runs', {
      params: { header: { 'X-AgentForge': 'proof', 'Idempotency-Key': 'intent' } }, body: { label: 'Example' },
    }),
  })
  onlineManager.setOnline(false)
  window.dispatchEvent(new Event('offline'))
  await expect(command.mutate()).rejects.toThrow('Check the connection')
  onlineManager.setOnline(true)
  window.dispatchEvent(new Event('online'))
  await recovery.client.resumePausedMutations()
  await tick()
  expect(http.mock.calls.every(([request]) => request.method === 'GET')).toBe(true)
  http.mockResolvedValueOnce(new Response('{}', { status: 409 }))
  await command.mutate()
  await tick(6000)
  expect(http.mock.calls.map(([request]) => request.method)).toEqual(['GET', 'GET', 'POST', 'GET', 'GET', 'GET'])
})

test('reopen a receipt by ID, validate its identity and read the related run without following links', async () => {
  await tick()
  const signal = new AbortController().signal
  http.mockResolvedValueOnce(Response.json({ operationId, runId, statusUrl: 'https://invalid.example/' }))
    .mockResolvedValueOnce(Response.json({ id: runId, stage: 'Waiting' }))
  await expect(recoverRun(recovery.api, operationId, signal)).resolves.toMatchObject({ stage: 'Waiting' })
  await expect(recoverRun(recovery.api, '../other', signal)).resolves.toBeNull()
  http.mockResolvedValueOnce(Response.json({ operationId: runId, runId }))
  await expect(recoverRun(recovery.api, operationId, signal)).rejects.toThrow('Receipt unavailable')
  expect(http.mock.calls.map(([r]) => [r.method, r.url])).toEqual([
    ['GET', origin + '/api/v1/session'], ['GET', origin + '/api/v1/receipts/' + operationId],
    ['GET', origin + '/api/v1/runs/' + runId], ['GET', origin + '/api/v1/receipts/' + operationId],
  ])
  http.mockResolvedValueOnce(new Response('{}', { status: 404 }))
  await expect(recoverRun(recovery.api, operationId, signal)).resolves.toBeNull()
})
