import { useEffect } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { Client } from 'openapi-fetch'
import type { components, paths } from './api'
import { Activity, Health } from './Monitoring'

type Schema = components['schemas']
type Read = Schema['ControlledRead']
type Snapshot = Schema['ControlSnapshot']
type Props = { api: Client<paths>, proof: string }
const endpoint = '/api/v1/administration/gateway/controls'

function useControls(api: Client<paths>, summary: boolean) {
  return useQuery({
    queryKey: ['controls', summary],
    refetchInterval: 2000,
    networkMode: 'always',
    retry: false,
    queryFn: async ({ signal }) => {
      const result = await api.GET(endpoint, { params: { query: { summary } }, signal })
      if (!result.data) throw new Error('Dispatch status unavailable')
      return result.data
    },
  })
}

export function DispatchNotice({ api }: Pick<Props, 'api'>) {
  const status = useControls(api, true)
  const paused = status.data?.controls.filter(c => c.held)
  if (status.isError) return <p role="alert">Dispatch status unknown. <a href="?operations">Check controls</a></p>
  if (!paused?.length) return null
  const emergency = paused.some(c => c.scope === 'Emergency')
  return <aside className={emergency ? 'hold warning' : 'hold'} aria-live="polite">
    <strong>{emergency ? 'Emergency hold active. New external operations are blocked, including reads.'
      : 'Dispatch paused · ' + paused.map(c => c.name).join(', ')}</strong>{' '}
    <a href="?operations">Review holds</a>
  </aside>
}

const reasons: Record<string, string> = {
  emergency_hold: 'Emergency hold', dispatch_paused: 'Dispatch paused', capacity: 'Waiting for capacity',
  eligible: 'Eligible for dispatch', awaiting_result: 'Waiting for the simulated result',
  grant_inactive: 'Grant inactive', grant_elapsed: 'Grant expired', run_ended: 'Run ended',
  settings_stale: 'Settings changed', permission_stale: 'Permission changed',
  read_unresolved: 'Previous read unresolved',
  evidence_unavailable: 'Evidence unavailable', approved_operation: 'Approved operation',
}

function blockers(read: Read, snapshot: Snapshot, clearing?: string) {
  return read.blockers.filter(id => id !== clearing)
    .map(id => snapshot.controls.find(c => c.id === id)?.name ?? id).join(', ')
}

function Identity({ read }: { read: Read }) {
  return <>
    <strong>{read.ticket} · {read.operation} · {read.resource}</strong>
    <p>{read.projectId} · {read.workflow} · {read.readerId}</p>
    <a href={'?inbox&runId=' + read.runId}>Review grant in Inbox · <code>{read.runId}</code></a>
  </>
}

function QueuePreview({ preview, target }: { preview: Snapshot, target: string }) {
  const queue = preview.work.filter(r => r.affected && r.state === 'Queued')
  return <>
    <strong>{queue.length} affected in queue · {queue.filter(r => r.eligible).length} eligible after release</strong>
    {queue.length > 0 && <ol>{queue.map(read => {
      const remaining = blockers(read, preview, target)
      return <li key={read.intentId}>
        <Identity read={read} />
        <p>{remaining ? 'Still held by ' + remaining : read.eligible ? 'Eligible after release'
          : 'Blocked · ' + (reasons[read.reason] ?? read.reason)}</p>
      </li>
    })}</ol>}
    <p>Only this hold will clear. The gateway checks eligibility again at dispatch. Denied reads stay denied.</p>
  </>
}

function Work({ snapshot, busy, complete }: {
  snapshot: Snapshot, busy: boolean, complete: (intent: string) => void
}) {
  const { work, reserved, capacity } = snapshot
  const groups = ['Active', 'Queued', 'Isolated', 'Completed', 'Denied']
  return <section aria-labelledby="work">
    <div className="row">
      <h2 id="work">Simulated reads</h2>
      <span>{reserved} of {capacity} slots reserved</span>
    </div>
    <p>Review or revoke grants in Inbox. An isolated read can return a late result, but it cannot advance.</p>
    {groups.map(state => {
      const reads = work.filter(r => r.state === state)
      if (!reads.length && state !== 'Active' && state !== 'Queued') return null
      const list = <ol aria-label={state + ' reads'}>{reads.map(read =>
        <li key={read.intentId}>
          <Identity read={read} />
          <p>{reasons[read.reason] ?? read.reason}{read.blockers.length > 0 && ' · ' + blockers(read, snapshot)}</p>
          {state !== 'Queued' && <p>
            {read.slotReserved ? 'Slot reserved' : 'No slot reserved'} · {read.copies} available copies ·{' '}
            {read.advanced ? 'Advanced' : 'No advancement'} · {read.unresolved ? 'Outcome unresolved' : 'Outcome recorded'}
          </p>}
          {read.unresolved && <button disabled={busy} onClick={() => complete(read.intentId)}>
            {state === 'Isolated' ? 'Return late result' : 'Return simulated result'}
          </button>}
        </li>)}</ol>
      const label = state + ' · ' + reads.length
      return state === 'Completed' || state === 'Denied'
        ? <details key={state}><summary>{label}</summary>{list}</details>
        : <div key={state}><h3>{label}</h3>{list}</div>
    })}
  </section>
}

export function Operations({ api, proof, generation }: Props & { generation: number }) {
  useEffect(() => {
    if (location.hash === '#audit') document.getElementById('audit')?.focus()
  }, [])
  return <div className="operations">
    <h1>Operations</h1>
    <nav aria-label="Operations sections">
      <a href="#health">Health</a><a href="#emergency">Dispatch controls</a>
      <a href="#work">Simulated reads</a><a href="#audit">Audit history</a>
    </nav>
    <Health api={api} />
    <Dispatch generation={generation} api={api} proof={proof} />
    <Activity api={api} />
  </div>
}

function Dispatch({ api, proof, generation }: Props & { generation: number }) {
  const client = useQueryClient()
  const current = useControls(api, false)
  // Freeze the reviewed queue. Live polling detects changed holds, and the
  // server verifies the preview token against current work on release.
  const preview = useMutation({
    mutationKey: ['release-preview', generation],
    gcTime: 0,
    networkMode: 'always',
    mutationFn: async (target: string) => {
      const result = await api.GET(endpoint, { params: { query: { preview: target } } })
      if (!result.data?.previewToken) throw new Error('Preview unavailable. Check the hold and preview again.')
      return { snapshot: result.data, generation }
    },
  })
  const submit = useMutation({
    networkMode: 'always',
    retry: false,
    mutationFn: async (body: Schema['ControlCommand']) => {
      const header = { 'X-AgentForge': proof, 'Idempotency-Key': crypto.randomUUID() }
      const result = await api.POST(endpoint, { params: { header }, body })
      if (!result.data) throw new Error(result.error?.title === 'controls_stale'
        ? 'Controls or work changed. Review current dispatch and preview again.'
        : result.error?.detail ?? 'Command unconfirmed. Check dispatch before trying again.')
      return result.data
    },
    onMutate: () => preview.reset(),
    onSettled: () => client.refetchQueries({ queryKey: ['controls', false], type: 'active' }),
  })
  const data = current.data
  if (current.isError) return <p role="alert">Dispatch status unknown. <a href="">Reload to check holds and work</a></p>
  if (!data) return <p>Checking dispatch…</p>

  const busy = submit.isPending
  const revision = data.revision
  function controlButton(control: Schema['DispatchControl']) {
    const { id, held, name, scope } = control
    const emergency = scope === 'Emergency'
    const review = preview.variables === id
    const snapshot = review && preview.data?.generation === generation && preview.data.snapshot
    const ready = snapshot && snapshot.revision === revision
    if (!held) return <button disabled={busy} className={emergency ? 'stop' : ''}
      onClick={() => submit.mutate({ action: 'Pause', target: id, expectedRevision: revision, previewToken: null })}>
      {emergency ? 'Apply emergency hold' : 'Pause dispatch · ' + name}
    </button>
    return <>
      <button disabled={busy || (review && preview.isPending)} className="secondary"
        onClick={() => { submit.reset(); preview.mutate(id) }}>
        Preview release · {name}
      </button>
      {review && preview.isPending && <p>Checking the queue…</p>}
      {review && preview.isError && <p role="alert">Preview unavailable. Check the hold and preview again.</p>}
      {snapshot && !ready && <p role="alert">Holds changed. Preview the release again.</p>}
      {snapshot && ready && <div className="review" role="region" aria-label={'Queue preview · ' + name}>
        <QueuePreview preview={snapshot} target={id} />
        <button disabled={busy} onClick={() => submit.mutate({
          action: 'Resume', target: id, expectedRevision: snapshot.revision, previewToken: snapshot.previewToken,
        })}>{emergency ? 'Clear emergency hold' : 'Resume dispatch · ' + name}</button>
        <button className="secondary" onClick={() => preview.reset()}>Cancel</button>
      </div>}
    </>
  }
  const emergency = data.controls.find(c => c.scope === 'Emergency')
  return <>
    {submit.isError && <p role="alert">{submit.error instanceof TypeError
      ? 'Command unconfirmed. Check dispatch before trying again.' : submit.error.message}</p>}
    {submit.isSuccess && <p role="status">{submit.data.action} recorded · Command <code>{submit.data.commandId}</code></p>}
    {emergency && <section aria-labelledby="emergency" className={emergency.held ? 'warning' : ''}>
      <h2 id="emergency">Emergency hold {emergency.held ? 'active' : 'off'}</h2>
      <p>Block all new external operations, including reads and connection checks.
        Local supervision continues. Calls already in flight may still return.</p>
      {controlButton(emergency)}
    </section>}
    <section aria-labelledby="dispatch">
      <h2 id="dispatch">Pause dispatch</h2>
      <p>Stop new assignments in one scope until you resume. Active work can continue.
        Every applicable pause must clear before a queued read can start.</p>
      {data.controls.filter(c => c.scope !== 'Emergency').map(control =>
        <div className="row scope" key={control.id}>
          <strong>{control.scope === 'Installation' ? control.name : control.scope + ' · ' + control.name}
            {control.held && <span className="badge">Paused</span>}</strong>
          {controlButton(control)}
        </div>)}
    </section>
    <Work snapshot={data} busy={busy} complete={intent => submit.mutate({
      action: 'Complete', target: intent, expectedRevision: revision, previewToken: null,
    })} />
  </>
}
