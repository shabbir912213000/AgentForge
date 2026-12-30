import { createRoot } from 'react-dom/client'
import { useState } from 'react'
import { QueryClientProvider, useMutation, useQuery } from '@tanstack/react-query'
import type { components } from './api'
import { ConsoleSession } from './recovery/ConsoleSession'
import { createRecovery, recoverRun } from './recovery/recovery'
import { Activity, Health } from './Monitoring'
import { finishIntent, intentKey, type StartIntent } from './intent'
import { Settings } from './Settings'
import { Inbox, Decisions } from './Inbox'
import { DispatchNotice, Operations } from './Operations'
import './style.css'

const recovery = createRecovery(leaveConsole)
const { api, client } = recovery
type Snapshot = components['schemas']['Snapshot']

function leaveConsole(forbidden: boolean) {
  // A forbidden resource can coexist with a valid session. Redirecting to
  // sign-in in that case would immediately redirect back to the console.
  if (forbidden) return
  document.body.hidden = true
  const receipt = new URLSearchParams(location.search).get('receipt')
  location.replace('/sign-in' + (receipt && /^[a-f\d-]{36}$/i.test(receipt) ? '?receipt=' + receipt : ''))
}

function useRunConsole(proof: string) {
  const [receipt, setReceipt] = useState(new URLSearchParams(location.search).get('receipt'))
  const installation = useQuery({
    queryKey: ['installation'],
    queryFn: async ({ signal }) => {
      const result = await api.GET('/api/v1/installation', { signal })
      if (!result.data) throw new Error('Installation unavailable')
      return result.data
    },
  })
  const active = installation.data
  const last = active && localStorage.getItem(active.id)
  const pendingStart = active ? localStorage.getItem(active.id + '/start') : null
  const run = useQuery<Snapshot | null>({
    queryKey: ['receipt', receipt],
    enabled: !!receipt,
    refetchInterval: q => ['Queued', 'Waiting'].includes(q.state.data?.stage ?? '') ? 1000 : false,
    queryFn: ({ signal }) => recoverRun(api, receipt!, signal),
  })
  const command = useMutation({
    mutationFn: async (request: StartIntent | Snapshot) => {
      const wait = 'revision' in request ? request : undefined
      const scope = active!.id + (wait ? '/' + wait.id + '/' + wait.revision : '/start')
      const key = intentKey(localStorage, scope, 'action' in request ? request : undefined)
      const header = { 'Idempotency-Key': key, 'X-AgentForge': proof }
      const result = wait
        ? await api.POST('/api/v1/runs/{id}/resume', {
            params: { header, path: { id: wait.id } }, body: { expectedRevision: wait.revision },
          })
        : await api.POST('/api/v1/runs', { params: { header }, body: { label: 'Fictional run' } })
      if (!result.data) throw new Error(result.error?.detail ?? 'Check the run and retry this command.')
      const id = result.data.operationId
      if (finishIntent(localStorage, scope, key)) localStorage.setItem(active!.id, id)
      history.replaceState(null, '', '?receipt=' + encodeURIComponent(id))
      setReceipt(id)
    },
  })
  // HTTP delivery can fail after commit. A refreshed snapshot is authoritative.
  const resumeRecorded = run.data?.history.some(item => item.action === 'Resume')
  return { active, last, pendingStart, run, receipt, command, installation, resumeRecorded }
}

function Console({ proof, generation }: { proof: string, generation: number }) {
  const project = new URLSearchParams(location.search).get('settings')
  const inbox = new URLSearchParams(location.search).has('inbox')
  const operations = new URLSearchParams(location.search).has('operations')
  const { active, last, pendingStart, run, receipt, command, installation, resumeRecorded } = useRunConsole(proof)
  const signOut = useMutation({
    mutationFn: async () => {
      const result = await api.DELETE('/api/v1/session', { params: { header: { 'X-AgentForge': proof } } })
      if (!result.response.ok) throw new Error('Sign-out failed')
      const channel = new BroadcastChannel('operator')
      channel.postMessage('signed-out')
      channel.close()
      recovery.deny()
    },
  })
  const data = run.data
  const pending = data?.history.some(h => h.disposition === 'Pending')
  return <>
    <header><div><strong><span aria-hidden="true">◆</span> AgentForge</strong>
      <span>Fictional installation · {active?.profile ?? 'Connecting'}</span>
      <button disabled={signOut.isPending} onClick={() => signOut.mutate()}>Sign out</button></div></header>
    <main id="run">
      {signOut.isError && <p role="alert">Sign-out unconfirmed. Reload and try again.</p>}
      <nav aria-label="Console">
        <a href="./" aria-current={!receipt && !operations && !inbox && project === null ? 'page' : undefined}>Home</a>
        <a href="?inbox" aria-current={inbox ? 'page' : undefined}>Inbox</a>
        <a href="?operations" aria-current={operations ? 'page' : undefined}>Operations</a>
        <a href="?settings=storefront" aria-current={project !== null ? 'page' : undefined}>Settings</a>
      </nav>
      {!operations && <DispatchNotice api={api} />}
      {operations ? <Operations api={api} proof={proof} generation={generation} /> :
        inbox ? <Inbox api={api} proof={proof} /> :
        project !== null ? <Settings api={api} proof={proof} projectId={project} generation={generation} /> : <>
      {!receipt && <>
        <h1>Home</h1>
        <Health api={api} brief />
        <Decisions api={api} />
      </>}
      <section>
        <div className="row">
          {receipt ? <h1>{data?.label ?? 'Fictional run'}</h1> : <h2>Fictional run</h2>}
          {data && <span className={'badge ' + data.stage} role="status">{data.stage}</span>}
        </div>
        {!receipt ? <>
          {pendingStart ? <>
            <p>A previous start is unconfirmed. Check Recent activity below. Retry the same request or
              start a separate run and replace the saved request.</p>
            <button disabled={command.isPending}
              onClick={() => command.mutate({ action: 'retry', pending: pendingStart })}>Retry start</button>
          </> : <p>Start a local workflow, inspect its saved wait and resume when ready.</p>}
          <button disabled={!active || command.isPending} className={pendingStart ? 'secondary' : undefined}
            onClick={() => command.mutate({ action: 'new', pending: pendingStart })}>
            {pendingStart ? 'Start new run' : 'Start run'}
          </button>
          {last && <a href={'?receipt=' + encodeURIComponent(last)}>Open last receipt</a>}
        </> : data ? <>
          <p>Run ID <code>{data.id}</code></p>
          {data.stage === 'Waiting' && <>
            <p>Wait revision {data.revision} · {pending ? 'Resume requested' : 'Ready for your confirmation'}</p>
            <button disabled={!active || pending || command.isPending || run.isError}
              onClick={() => command.mutate(data)}>Resume run</button>
          </>}
          {data.stage === 'Completed' && <p>The worker recorded completion. <a href="./">Start another run</a></p>}
          {data.stage === 'Failed' && <p>Execution stopped. Check the worker and start a new run.</p>}
          <a href={'?receipt=' + receipt}>Permanent status link</a>
        </> : run.data === null ? <p>Receipt not found. <a href="./">Return home</a></p>
          : !run.isError && <p>Looking up receipt…</p>}
        {(run.isError || installation.isError) && <p role="alert">Status unavailable. Reload to check the installation and receipt.</p>}
        {command.isError && !resumeRecorded && <p role="alert">{command.error.message} Check status before retrying.</p>}
      </section>
      {data && <History run={data} />}
      {!receipt && <Activity api={api} brief />}
      </>}
      <footer>Installation <code>{active?.id}</code></footer>
    </main>
  </>
}

function History({ run }: { run: Snapshot }) {
  return <section>
        <h2>Outcome history</h2>
        <ol>{run.history.map(item => <li key={item.operationId}>
          <div className="row"><strong>{item.action} · {item.disposition}</strong>
            <span>{item.decision ?? 'Awaiting worker'}</span></div>
          <time>{new Date(item.decidedAt ?? item.submittedAt).toISOString()}</time>
          <a href={'?receipt=' + item.operationId}>Receipt <code>{item.operationId}</code></a>
        </li>)}</ol>
      </section>
}

createRoot(document.getElementById('root')!).render(
  <QueryClientProvider client={client}>
    <ConsoleSession recovery={recovery}>
      {(proof, generation) => <Console proof={proof} generation={generation} />}
    </ConsoleSession>
  </QueryClientProvider>,
)
