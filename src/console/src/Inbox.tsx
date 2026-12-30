import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { Client } from 'openapi-fetch'
import type { components, paths } from './api'
import { validId } from './recovery/recovery'

type Schema = components['schemas']
type Group = Schema['PermissionGroup']
type Item = Schema['PermissionItem']
type Props = { api: Client<paths>, proof: string }
const endpoint = '/api/v1/administration/gateway/permissions'
const date = (value: string) => new Date(value).toLocaleString(undefined, { timeZoneName: 'short' })

export function useInbox(api: Client<paths>, runId?: string) {
  return useQuery({
    queryKey: ['permissions', runId],
    enabled: runId === undefined || validId.test(runId),
    refetchInterval: 2000,
    queryFn: async ({ signal }) => {
      const result = await api.GET(endpoint, { params: { query: { runId } }, signal })
      if (!result.data) throw new Error('Inbox unavailable')
      return result.data
    },
  })
}

function awaitingResult(item: Item) {
  return item.dispatch?.outcome === 'Active' || item.dispatch?.outcome === 'Isolated'
}

function needsDecision(group: Group, item: Item) {
  return !group.ended && !group.stale && !awaitingResult(item)
    && ['Pending', 'Expired', 'Elapsed'].includes(item.current.state)
}

function attention(group: Group) {
  if (group.requests.some(item => needsDecision(group, item))) return 'Needs you'
  if (group.requests.some(r => awaitingResult(r) || (!group.stale && !group.ended && r.current.state === 'Granted' && !r.dispatch)))
    return 'Waiting elsewhere'
  return 'Updates'
}

function nextDeadline(group: Group) {
  return Math.min(...group.requests.filter(r => needsDecision(group, r)).map(r => Date.parse(r.deadline)))
}

export function Decisions({ api }: Pick<Props, 'api'>) {
  const { data, isError } = useInbox(api)
  const groups = data?.groups ?? []
  const count = groups.reduce((total, group) => total + group.requests.filter(r => needsDecision(group, r)).length, 0)
  const waiting = groups.filter(g => attention(g) === 'Waiting elsewhere').length
  return <section aria-labelledby="decisions">
    <h2 id="decisions">Needs you</h2>
    {isError ? <p>Unable to check permissions.</p> : !data ? <p>Checking permissions…</p> : <>
      <p>{count ? count + ' permission decisions or expired requests to review.' : 'No permissions need review.'}
        {' '}<a href="?inbox">Review requests</a></p>
      {waiting > 0 && <p>{waiting} runs waiting on dispatch or results. <a href="?operations#work">Check active reads</a></p>}
    </>}
  </section>
}

export function Inbox({ api, proof }: Props) {
  const client = useQueryClient()
  const runId = new URLSearchParams(location.search).get('runId') ?? undefined
  const inbox = useInbox(api, runId)
  const submit = useMutation({
    mutationFn: async (body: Schema['PermissionCommand']) => {
      const header = { 'X-AgentForge': proof, 'Idempotency-Key': crypto.randomUUID() }
      const response = await api.POST(endpoint, { params: { header }, body })
      if (!response.data) throw new Error(response.error?.detail ?? 'Decision unconfirmed. Check the audit before retrying.')
      return response.data
    },
    onSettled: () => client.refetchQueries({ queryKey: ['permissions', runId], type: 'active' }),
  })
  const data = inbox.data
  if (!inbox.isEnabled) return <p role="alert">Invalid run ID. <a href="?inbox">Show all runs</a></p>
  if (inbox.isError && !data) return <p role="alert">Inbox unavailable. <a href="">Reload Inbox</a></p>
  if (!data) return <p>Loading Inbox…</p>
  const seconds = Number(data.onceSeconds)
  const duration = seconds % 60 ? seconds + ' seconds' : seconds / 60 + ' minutes'
  return <div className="permissions">
    <div className="row">
      <h1>Inbox</h1>
      {runId && <a href="?inbox">Show all runs</a>}
    </div>
    <p>Permissions for fictional reads. A decision grants no write access and settles no requirement.</p>
    {inbox.isError && <p role="alert">Permission status is stale. Waiting for the next refresh.</p>}
    {submit.isError && <p role="alert">{submit.error instanceof TypeError
      ? 'Decision unconfirmed. Check the audit before retrying.' : submit.error.message}</p>}
    {submit.isSuccess && <p role="status">Decision recorded. See each operation for its outcome.</p>}
    {!data.groups.length && <section>
      <h2>No permission requests</h2>
      <p><a href="?settings=storefront">Simulate a read</a> with a reader set to Ask.</p>
    </section>}
    {['Needs you', 'Waiting elsewhere', 'Updates'].map(category => {
      const groups = data.groups.filter(group => attention(group) === category)
      if (!groups.length) return null
      return <div key={category}>
        <h2>{category}</h2>
        {groups.sort((a, b) => nextDeadline(a) - nextDeadline(b)).map(group =>
          <Batch key={group.runId + data.revision} group={group} duration={duration}
            busy={submit.isPending || inbox.isError} decide={(choice, items, deferCompletion = false) => submit.mutate({
              choice, deferCompletion, runId: group.runId, expectedRevision: data.revision,
              selected: items.map(item => ({ requestId: item.id, expectedEvent: item.current.id })),
            })} />)}
      </div>
    })}
  </div>
}

function Deadline({ item }: { item: Item }) {
  const [now, tick] = useState(Date.now)
  useEffect(() => {
    const timer = window.setInterval(() => tick(Date.now()), 1000)
    return () => window.clearInterval(timer)
  }, [])
  const expires = Date.parse(item.deadline)
  const seconds = Math.round((expires - Date.parse(item.current.at)) / 1000)
  const rule = seconds % 3600 === 0 ? seconds / 3600 + ' elapsed hours'
    : seconds % 60 === 0 ? seconds / 60 + ' elapsed minutes' : seconds + ' elapsed seconds'
  const remaining = Math.ceil((expires - now) / 1000)
  return <>
    <time dateTime={item.deadline}>Automatic denial at {date(item.deadline)} · {rule}, including nights and weekends</time>
    <span>{remaining <= 0 ? 'Deadline reached. Checking the outcome…'
      : Math.floor(remaining / 3600) + 'h ' + Math.floor(remaining % 3600 / 60) + 'm ' + remaining % 60 + 's remaining'}</span>
  </>
}

function RunScope({ selected, project }: { selected: Item[], project: string }) {
  const actions = new Set(selected.map(item => item.action))
  return <ul aria-label="Run grant scope">{Array.from(actions, action => {
    const items = selected.filter(item => item.action === action)
    const local = items.find(item => item.targetProject === project)
    const outside = new Set(items.filter(item => item.targetProject !== project)
      .map(item => `${item.resourceName} (${item.resource} at ${item.revision}) in ${item.targetProject}`))
    return <li key={action}>
      <strong>{action}</strong>
      {local && <p>{action === 'ReadTickets'
        ? `All tickets in ${project} (tracker scope ${local.resource}).`
        : `All mapped repositories in ${project}.`}</p>}
      {outside.size > 0 && <p>Allow access only for the named resources outside {project} · {Array.from(outside).join(', ')}.</p>}
    </li>
  })}</ul>
}

function Batch({ group, duration, busy, decide }: {
  group: Group, duration: string, busy: boolean, decide: (choice: string, items: Item[], deferCompletion?: boolean) => void
}) {
  const [selection, select] = useState<string[]>([])
  const [defer, setDefer] = useState(false)
  const actionable = !group.ended && !group.stale
  const pending = group.requests.filter(r => r.current.state === 'Pending' && actionable)
  const selected = pending.filter(r => selection.includes(r.current.id))
  const canSave = selected.length > 0 && selected.every(r => r.targetProject === group.projectId)

  return <section aria-labelledby={group.runId}>
    <div className="row">
      <h2 id={group.runId}>{group.ticket} · {group.readerName}</h2>
      <span className={pending.length ? 'badge' : 'badge Completed'}>
        {group.ended ? 'Ended' : group.stale ? 'Settings changed' : pending.length + ' pending'}
      </span>
    </div>
    <p>{group.projectId} · {group.connection} connection<br />Run <code>{group.runId}</code></p>
    {group.stale && !group.ended && <p>Settings changed. Review the target and <a href={'?settings=' + group.projectId}>
      start a new simulation</a> before granting access.</p>}
    <fieldset disabled={busy}>
      {pending.length > 0 && <label>
        <input type="checkbox" checked={selected.length === pending.length}
          onChange={e => select(e.target.checked ? pending.map(r => r.current.id) : [])} />
        Select all displayed pending requests
      </label>}
      <ol>{group.requests.map(item => {
        const event = item.current
        const name = item.operation + ' · ' + item.resourceName
        const receipt = item.dispatch
        const unresolved = awaitingResult(item)
        const active = actionable && event.state === 'Granted'
        const timeout = ['Expired', 'Elapsed'].includes(event.state)
        const revocable = active && (event.choice === 'Run' || !receipt || receipt.outcome === 'Active')
        return <li key={item.id}>
          <div className="row">
            {pending.includes(item) ? <label>
              <input type="checkbox" checked={selected.includes(item)}
                onChange={e => select(e.target.checked ? [...selection, event.id] : selection.filter(id => id !== event.id))} />
              {name}
            </label> : <strong>{name}</strong>}
            <strong>{event.state === 'Granted' && receipt ? receipt.outcome + ' · ' + event.choice : event.state}</strong>
          </div>
          <p>{item.action} · {group.projectId} → {item.targetProject} · {item.resource} at {item.revision}</p>
          <p>Current policy in {group.projectId} · {item.currentPolicy}</p>
          <p>Check whether {group.readerName} can retrieve {item.resourceName} for {group.ticket}.
            {' '}{item.reason === 'outside_project'
              ? 'The request crossed into another project.'
              : 'The policy was Ask when this read was requested.'}
            {pending.includes(item) && item.currentPolicy === 'Allow' && ' This read still requires a decision.'}
            {' '}{item.impact}</p>
          {event.state === 'Pending' && <Deadline item={item} />}
          {timeout && !unresolved && <p>Time expired. Access denied. A new approval permits this unchanged operation once for {duration}.</p>}
          {timeout && actionable && !unresolved && <button onClick={() => decide('Resume', [item])}>Approve and resume</button>}
          {unresolved && <p>Outcome unresolved. {timeout && 'The grant expired. '}
            Return the simulated result in <a href="?operations">Operations</a>
            {timeout && actionable && ' before approving another read'}.</p>}
          {active && (!receipt || receipt.outcome === 'Active') && <p>{event.until && 'Grant expires ' + date(event.until) + '. '}
            <a href="?operations">Inspect dispatch and active reads</a></p>}
          {revocable && event.choice === 'Covered' && <p>Revoking stops all reads of this resource under the same run grant.</p>}
          {revocable &&
            <button className="secondary" onClick={() => decide('Revoke', [item])}>
              {event.choice === 'Run' ? 'Revoke run grant' : 'Revoke grant'}
            </button>}
          {receipt && <p>Dispatch {receipt.outcome} · {receipt.reason}</p>}
          {receipt?.reason === 'evidence_unavailable' && <p>
            Check the fictional credential and test the connection in <a href={'?settings=' + group.projectId}>Settings</a>.
          </p>}
          <details>
            <summary>Permission audit</summary>
            <p>Request <code>{item.id}</code></p>
            {item.history.map(e => <p key={e.id}>{e.choice} · {e.state} · {date(e.at)}
              {e.explicitlySelected === true && ' · Selected by operator'}
              {e.explicitlySelected === false && e.choice !== 'End' && ' · Included by scope'}
              {e.until && ' · Valid until ' + date(e.until)}
              {e.commandId && <><br />Command <code>{e.commandId}</code></>}</p>)}
            {receipt?.decisionId && <p>Read decision <code>{receipt.decisionId}</code></p>}
          </details>
        </li>
      })}</ol>
      {selected.length > 0 && <div className="choices">
        <strong>{selected.length} selected</strong>
        <p>Allow once covers each selected operation for {duration} from approval.</p>
        <p>Allow for this run covers pending and future reads and searches until the run ends.</p>
        <RunScope selected={selected} project={group.projectId} />
        {canSave && <p>Always allow saves Allow for this reader and these actions across {group.projectId} in future runs.</p>}
        <label><input type="checkbox" checked={defer} onChange={e => setDefer(e.target.checked)} />
          Simulate a delayed response for Allow once or Allow for this run
        </label>
        {defer && <p>Each dispatched read reserves a slot. Return the result in Operations or revoke access here.</p>}
        <button onClick={() => decide('Once', selected, defer)}>Allow once</button>
        <button onClick={() => decide('Run', selected, defer)}>Allow for this run</button>
        {canSave && <button disabled={defer} onClick={() => decide('Always', selected)}>Always allow</button>}
        <button className="deny" onClick={() => decide('Deny', selected)}>Deny</button>
      </div>}
      {!group.ended && <button className="secondary" onClick={() => decide('End', [])}>End simulation</button>}
    </fieldset>
  </section>
}
