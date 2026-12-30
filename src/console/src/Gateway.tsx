import { useEffect, useRef, useState } from 'react'
import type { Client } from 'openapi-fetch'
import type { paths, components } from './api'
import { useInbox } from './Inbox'

type Schema = components['schemas']
type Props = {
  api: Client<paths>
  proof: string
  snapshot: Schema['SettingsSnapshot']
  scope: Schema['ProjectScope']
}

const operations = [
  ['Repository', 'Read repository'],
  ['RepositorySearch', 'Search repository'],
  ['CachedRepository', 'Read cached evidence'],
  ['GraphNeighbor', 'Follow catalog neighbor'],
  ['Ticket', 'Read ticket'],
  ['TicketSearch', 'Search tickets'],
]

const reasons: Record<string, string> = {
  outside_project: 'This resource belongs to another project. The read needs permission.',
  permission_required: 'The reader needs permission for this action.',
  action_denied: 'The reader has no grant for this action.',
  unmapped_resource: 'No project maps this resource.',
  evidence_unavailable: 'Check the shared credential and test the connection.',
  stale_assignment: 'Settings changed. Reload and review the saved revision.',
  emergency_hold: 'Emergency hold blocks new reads. Review the hold in Operations.',
  dispatch_paused: 'Dispatch is paused. Review the affected scopes in Operations.',
}

// A replacement grant cannot revive evidence returned under an earlier one.
export function retainsRunEvidence(group: Schema['PermissionGroup'] | undefined,
  eventId: Schema['ReadResult']['runGrantEventId'], action: string, evidence: Schema['ReadEvidence']) {
  if (!eventId || !group || group.stale || group.ended) return false
  const grant = group.requests.find(r => r.current.id === eventId)
  if (!grant || grant.current.state !== 'Granted' || grant.current.choice !== 'Run' || grant.action !== action)
    return false
  if (grant.targetProject !== group.projectId &&
      (grant.resource !== evidence.resourceId || grant.revision !== evidence.revision)) return false

  // Match GatewayStore.Wait.RevokedCoverage. A withdrawal names the Covered
  // event, which in turn names the Run event that authorized this target.
  return !group.requests.some(r => r.current.state === 'Revoked' && r.targetProject === grant.targetProject
    && r.resource === evidence.resourceId && r.revision === evidence.revision
    && r.history.some(e => e.id === r.current.source && e.choice === 'Covered' && e.source === eventId))
}

// This check can only discard a one-off result. It never fetches evidence.
function RunEvidence({ api, attempt, eventId, action, evidence, discard }: Pick<Props, 'api'> & {
  attempt: Schema['ReaderAttempt'], eventId: Schema['ReadResult']['runGrantEventId'],
  action: string, evidence: Schema['ReadEvidence'], discard: () => void
}) {
  const inbox = useInbox(api, attempt.runId)
  const group = inbox.data?.groups.find(g => g.runId === attempt.runId && g.projectId === attempt.projectId
    && g.readerId === attempt.readerId)
  const withdrawn = inbox.isError || !retainsRunEvidence(group, eventId, action, evidence)
  useEffect(() => {
    if (!inbox.isPending && withdrawn) discard()
  }, [inbox.isPending, withdrawn, discard])
  return withdrawn ? null : <p>Evidence at {evidence.revision} · {evidence.content}</p>
}

export function Gateway({ api, proof, snapshot, scope }: Props) {
  const project = snapshot.projects.find(p => p.id === scope.projectId)!
  const [readerId, reader] = useState(project.agents[0].definition.id)
  const [operation, select] = useState('Repository')
  const [repository, choose] = useState(project.mappings[0]?.repositoryId ?? snapshot.catalog[0]?.id ?? '')
  const [tracker, setTracker] = useState(project.trackerScope)
  const [result, show] = useState<Schema['ReadResult']>()
  const [attempt, remember] = useState<Schema['ReaderAttempt']>()
  const [pending, wait] = useState(false)
  const [error, report] = useState('')
  const ticket = operation === 'Ticket' || operation === 'TicketSearch'
  // A settings refresh can remove the simulator while its assignment is
  // being created. Never send the following read from an obsolete view.
  const active = useRef<AbortController | null>(null)
  useEffect(() => () => active.current?.abort(), [])

  function clear() {
    show(undefined)
    report('')
  }

  async function simulate(existing?: Schema['ReaderAttempt']) {
    if (active.current) return
    active.current = new AbortController()
    const { signal } = active.current
    clear()
    wait(true)
    try {
      const header = { 'X-AgentForge': proof }
      if (!existing) {
        const start = await api.POST('/api/v1/administration/gateway/simulations', {
          params: { header: { ...header, 'Idempotency-Key': crypto.randomUUID() } },
          body: { scope, readerId }, signal,
        })
        if (signal.aborted) return
        if (!start.data) {
          report(start.error?.detail ?? 'Simulation unavailable. Reload Settings.')
          return
        }
        existing = start.data.attempt
        remember(existing)
      }
      const { runId, attemptId } = existing
      const reply = await api.POST('/api/v1/administration/gateway/reads', {
        params: { header }, signal,
        body: { runId, attemptId, projectId: scope.projectId, readerId, operation,
          resourceId: ticket ? tracker : repository },
      })
      if (!reply.data) report('Read unconfirmed. Check the connection and reload Settings.')
      else show(reply.data)
    } catch {
      report('Read unconfirmed. Check the connection and reload Settings.')
    } finally {
      active.current = null
      wait(false)
    }
  }

  return <section aria-labelledby="simulator">
    <h2 id="simulator">Simulate a read</h2>
    <p>Check saved permissions in {project.name} with fictional evidence. An Ask waits in Inbox.
      Choose another operation to group reads in the same simulation.</p>
    <fieldset disabled={pending} onChange={clear}>
      <label className="row">Reader
        <select value={readerId} onChange={e => { reader(e.target.value); remember(undefined) }}>
          {project.agents.map(({ definition }) =>
            <option key={definition.id} value={definition.id}>{definition.name}</option>)}
        </select>
      </label>
      <label className="row">Operation
        <select value={operation} onChange={e => select(e.target.value)}>
          {operations.map(([id, title]) => <option key={id} value={id}>{title}</option>)}
        </select>
      </label>
      {ticket ? <label className="row">Tracker scope
        <select value={tracker} onChange={e => setTracker(e.target.value)}>
          {snapshot.projects.map(p => <option key={p.id}>{p.trackerScope}</option>)}
        </select>
      </label> : <label className="row">Repository
        <select value={repository} onChange={e => choose(e.target.value)}>
          {snapshot.catalog.map(r => <option key={r.id} value={r.id}>{r.name}</option>)}
        </select>
      </label>}
      <button type="button" onClick={() => void simulate()}>{pending ? 'Checking…' : 'Check read access'}</button>
      {attempt && <button type="button" className="secondary" onClick={() => void simulate(attempt)}>
        Add read to this run
      </button>}
    </fieldset>
    <div aria-live="polite">
      {error && <p role="alert">{error} <a href="">Reload settings</a></p>}
      {result && <div className="preview">
        <strong>{result.decision.outcome} · {result.decision.route} · Adapter calls {result.decision.adapterCalls}</strong>
        {result.decision.outcome === 'Ask' && attempt && <p>
          <a href={'?inbox&runId=' + attempt.runId}>Review this run in Inbox</a>
        </p>}
        {!result.evidence
          ? <p>{reasons[result.decision.reason] ?? 'Access refused. Reload and review saved permissions.'}</p>
          : result.decision.reason === 'run_grant'
            ? attempt && <RunEvidence api={api} attempt={attempt} eventId={result.runGrantEventId} action={result.decision.action}
              evidence={result.evidence} discard={() => {
                show(undefined)
                remember(undefined)
                report('The run grant could not be confirmed. Check permissions in Inbox.')
              }} />
            : <p>Evidence at {result.evidence.revision} · {result.evidence.content}</p>}
        <details>
          <summary>Audit reference</summary>
          <p>Decision <code>{result.decision.id}</code><br />Trace <code>{result.decision.traceId}</code></p>
          <time dateTime={result.decision.recordedAt}>{new Date(result.decision.recordedAt).toLocaleString()}</time>
        </details>
      </div>}
    </div>
  </section>
}
