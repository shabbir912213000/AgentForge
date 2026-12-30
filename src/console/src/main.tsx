import { createRoot } from 'react-dom/client'
import { useEffect, useState } from 'react'
import { QueryClient, QueryClientProvider, useMutation, useQuery } from '@tanstack/react-query'
import createClient from 'openapi-fetch'
import type { paths, components } from './api'
import { intentKey } from './intent'
import { Settings } from './Settings'
import { Inbox } from './Inbox'
import { DispatchNotice, Operations } from './Operations'
import './style.css'

const api = createClient<paths>()
const client = new QueryClient()
type Snapshot = components['schemas']['Snapshot']

function leaveConsole() {
  document.body.hidden = true
  client.clear()
  const receipt = new URLSearchParams(location.search).get('receipt')
  location.replace('/sign-in' + (receipt && /^[a-f\d-]{36}$/i.test(receipt) ? '?receipt=' + receipt : ''))
}

api.use({
  onResponse({ response }) {
    if (response.status === 401) leaveConsole()
  },
})

function Session() {
  const session = useQuery({
    queryKey: ['session'],
    refetchInterval: 10000,
    retry: false,
    queryFn: async () => {
      const result = await api.GET('/api/v1/session')
      if (!result.data) throw new Error('Session unavailable')
      return result.data
    },
  })
  const expiresAt = session.data?.expiresAt
  useEffect(() => {
    if (!expiresAt) return
    const delay = Math.min(Date.parse(expiresAt) - Date.now(), 2147483647)
    const timeout = window.setTimeout(leaveConsole, delay)
    const channel = new BroadcastChannel('operator')
    channel.onmessage = leaveConsole
    const onShow = (event: PageTransitionEvent) => {
      if (event.persisted) location.reload()
    }
    window.addEventListener('pageshow', onShow)
    return () => {
      window.clearTimeout(timeout)
      channel.close()
      window.removeEventListener('pageshow', onShow)
    }
  }, [expiresAt])
  if (session.isError) return <main><p role="alert">Session unavailable. <a href="">Reload to check again</a></p></main>
  return session.data ? <Console proof={session.data.requestToken} /> : <main>Checking session…</main>
}

function useRunConsole(proof: string) {
  const [receipt, setReceipt] = useState(new URLSearchParams(location.search).get('receipt'))
  const installation = useQuery({
    queryKey: ['installation'],
    queryFn: async () => {
      const result = await api.GET('/api/v1/installation')
      if (!result.data) throw new Error('Installation unavailable')
      return result.data
    },
  })
  const active = installation.data
  const last = active && localStorage.getItem(active.id)
  const run = useQuery({
    queryKey: ['receipt', receipt],
    enabled: !!receipt,
    refetchInterval: q => ['Completed', 'Failed'].includes(q.state.data?.stage ?? '') ? false : 1000,
    queryFn: async () => {
      const status = await api.GET('/api/v1/receipts/{id}', { params: { path: { id: receipt! } } })
      if (!status.data) throw new Error('Receipt unavailable')
      const response = await api.GET('/api/v1/runs/{id}', { params: { path: { id: status.data.runId } } })
      if (!response.data) throw new Error('Run unavailable')
      return response.data
    },
  })
  const command = useMutation({
    mutationFn: async (wait?: Snapshot) => {
      const scope = active!.id + (wait ? '/' + wait.id + '/' + wait.revision : '/start')
      const header = { 'Idempotency-Key': intentKey(localStorage, scope), 'X-AgentForge': proof }
      const result = wait
        ? await api.POST('/api/v1/runs/{id}/resume', {
            params: { header, path: { id: wait.id } }, body: { expectedRevision: wait.revision },
          })
        : await api.POST('/api/v1/runs', { params: { header }, body: { label: 'Fictional run' } })
      if (!result.data) throw new Error(result.error?.detail ?? 'Check the run and retry this command.')
      const id = result.data.operationId
      localStorage.setItem(active!.id, id)
      history.replaceState(null, '', '?receipt=' + id)
      setReceipt(id)
      localStorage.removeItem(scope)
    },
  })
  // HTTP delivery can fail after commit. A refreshed snapshot is authoritative.
  const resumeRecorded = run.data?.history.some(item => item.action === 'Resume')
  return { active, last, run, receipt, command, installation, resumeRecorded }
}

function Console({ proof }: { proof: string }) {
  const project = new URLSearchParams(location.search).get('settings')
  const inbox = new URLSearchParams(location.search).has('inbox')
  const operations = new URLSearchParams(location.search).has('operations')
  const { active, last, run, receipt, command, installation, resumeRecorded } = useRunConsole(proof)
  const signOut = useMutation({
    mutationFn: async () => {
      const result = await api.DELETE('/api/v1/session', { params: { header: { 'X-AgentForge': proof } } })
      if (!result.response.ok) throw new Error('Sign-out failed')
      const channel = new BroadcastChannel('operator')
      channel.postMessage('signed-out')
      channel.close()
      leaveConsole()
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
      <nav aria-label="Console"><a href="./">Runs</a> · {inbox ? 'Inbox' : <a href="?inbox">Inbox</a>} · {' '}
        {operations ? 'Operations' : <a href="?operations">Operations</a>} · {' '}
        {project === null ? <a href="?settings=storefront">Settings</a> : 'Settings'}</nav>
      {!operations && <DispatchNotice api={api} />}
      {operations ? <Operations api={api} proof={proof} /> :
        inbox ? <Inbox api={api} proof={proof} /> :
        project !== null ? <Settings api={api} proof={proof} projectId={project} /> : <>
      <section>
        <div className="row">
          <h1>{data?.label ?? 'Fictional run'}</h1>
          {data && <span className={'badge ' + data.stage} role="status">{data.stage}</span>}
        </div>
        {!receipt ? <>
          <p>Start a local workflow, inspect its saved wait and resume when ready.</p>
          <button disabled={!active || command.isPending} onClick={() => command.mutate(undefined)}>Start run</button>
          {last && <a href={'?receipt=' + last}>Open last receipt</a>}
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
        </> : !run.isError && <p>Looking up receipt…</p>}
        {(run.isError || installation.isError) && <p role="alert">Status unavailable. Reload to check the installation and receipt.</p>}
        {command.isError && !resumeRecorded && <p role="alert">{command.error.message} Check status before retrying.</p>}
      </section>
      {data && <History run={data} />}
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
  <QueryClientProvider client={client}><Session /></QueryClientProvider>,
)
