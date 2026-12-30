import { useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import type { createRecovery, RecoveryStatus } from './recovery'

type Props = {
  recovery: ReturnType<typeof createRecovery>
  children: (proof: string, generation: number) => ReactNode
}

export function ConsoleSession({ recovery, children }: Props) {
  const view = useRef<HTMLDivElement>(null)
  const [status, setStatus] = useState<RecoveryStatus>({ phase: 'checking', live: false })

  useLayoutEffect(() => recovery.start(next => {
    // A freeze or pagehide handler may be the last code to run before suspension.
    // Mask synchronously, then keep safe in-memory edits mounted while offline.
    if (next.phase !== 'ready' && view.current) {
      view.current.hidden = view.current.inert = true
      view.current.querySelectorAll<HTMLInputElement>('input[type="password"]').forEach(field => { field.value = '' })
    }
    setStatus(next)
  }), [recovery])

  useLayoutEffect(() => {
    if (view.current) view.current.hidden = view.current.inert = status.phase !== 'ready'
  }, [status])

  return <>
    <aside className="connection" aria-label="Connection" aria-live="polite">
      {status.phase === 'checking' && 'Checking access…'}
      {status.phase === 'denied' && <>Access denied. <a href="./">Check access again</a></>}
      {status.phase === 'unavailable' && <>
        <span role="alert">Connection unavailable. Data is stale and hidden.</span>{' '}
        <button onClick={recovery.refresh}>Check again</button>
      </>}
      {status.phase === 'ready' && <span>{status.live ? 'Live updates' : 'Refreshing over HTTP'}</span>}
      {status.refreshedAt && <time dateTime={new Date(status.refreshedAt).toISOString()}>
        Last refresh {new Date(status.refreshedAt).toLocaleTimeString()}
      </time>}
    </aside>
    <div ref={view} hidden={status.phase !== 'ready'} inert={status.phase !== 'ready'}>
      {status.proof && children(status.proof, status.generation ?? 0)}
    </div>
  </>
}
