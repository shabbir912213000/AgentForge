import { createRoot } from 'react-dom/client'
import { useState } from 'react'
import { QueryClient, QueryClientProvider, useMutation, useQuery } from '@tanstack/react-query'
import createClient from 'openapi-fetch'
import type { paths, components } from './api'
import { intentKey } from './intent'
import './style.css'

const api = createClient<paths>()
const client = new QueryClient()
type Snapshot = components['schemas']['Snapshot']

function useRunConsole() {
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
      const header = { 'Idempotency-Key': intentKey(localStorage, scope), 'X-AgentForge': 'fictional' }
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

function Console() {
  const { active, last, run, receipt, command, installation, resumeRecorded } = useRunConsole()
  const data = run.data
  const pending = data?.history.some(h => h.disposition === 'Pending')
  return <>
    <header><div><strong><span aria-hidden="true">◆</span> AgentForge</strong>
      <span>Fictional installation · {active?.profile ?? 'Connecting'}</span></div></header>
    <main id="run">
      <nav><a href="./">Runs</a> / {receipt ? 'Run details' : 'New run'}</nav>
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
  <QueryClientProvider client={client}><Console /></QueryClientProvider>,
)
