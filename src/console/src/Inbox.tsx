import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import type { Client } from 'openapi-fetch'
import type { components, paths } from './api'

type Schema = components['schemas']
type Group = Schema['PermissionGroup']
type Item = Schema['PermissionItem']
type Props = { api: Client<paths>, proof: string }
const endpoint = '/api/v1/administration/gateway/permissions'
const date = (value: string) => new Date(value).toLocaleString(undefined, { timeZoneName: 'short' })

export function Inbox({ api, proof }: Props) {
  const runId = new URLSearchParams(location.search).get('runId') ?? undefined
  const inbox = useQuery({
    queryKey: ['permissions', runId],
    refetchInterval: 2000,
    retry: false,
    queryFn: async () => {
      const result = await api.GET(endpoint, { params: { query: { runId } } })
      if (!result.data) throw new Error('Inbox unavailable')
      return result.data
    },
  })
  const submit = useMutation({
    mutationFn: async (body: Schema['PermissionCommand']) => {
      const header = { 'X-AgentForge': proof, 'Idempotency-Key': crypto.randomUUID() }
      const response = await api.POST(endpoint, { params: { header }, body })
      if (!response.data) throw new Error(response.error?.detail ?? 'Decision unconfirmed. Check the audit before retrying.')
      return response.data
    },
    onSettled: async () => { await inbox.refetch() },
  })
  const data = inbox.data
  if (inbox.isError) return <p role="alert">Inbox unavailable. <a href="">Reload Inbox</a></p>
  if (!data) return <p>Loading Inbox…</p>
  const seconds = Number(data.onceSeconds)
  const duration = seconds % 60 ? seconds + ' seconds' : seconds / 60 + ' minutes'
  return <div className="permissions">
    <div className="row">
      <h1>Inbox</h1>
      {runId && <a href="?inbox">Show all runs</a>}
    </div>
    <p>Permissions for fictional reads. A decision grants no write access and settles no requirement.</p>
    {submit.isError && <p role="alert">{submit.error instanceof TypeError
      ? 'Decision unconfirmed. Check the audit before retrying.' : submit.error.message}</p>}
    {submit.isSuccess && <p role="status">Decision recorded. See each operation for its outcome.</p>}
    {!data.groups.length && <section>
      <h2>No permission requests</h2>
      <p><a href="?settings=storefront">Simulate a read</a> with a reader set to Ask.</p>
    </section>}
    {data.groups.map(group => <Batch key={group.runId + data.revision} group={group} duration={duration}
      busy={submit.isPending} decide={(choice, items, deferCompletion = false) => submit.mutate({
        choice, deferCompletion, runId: group.runId, expectedRevision: data.revision,
        selected: items.map(item => ({ requestId: item.id, expectedEvent: item.current.id })),
      })} />)}
  </div>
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
        const unresolved = receipt?.outcome === 'Active' || receipt?.outcome === 'Isolated'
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
          {event.state === 'Pending' && <time dateTime={item.deadline}>Automatic denial at {date(item.deadline)}</time>}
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
