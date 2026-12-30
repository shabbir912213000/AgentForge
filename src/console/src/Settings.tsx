import { useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import type { Client } from 'openapi-fetch'
import type { paths, components } from './api'
import { Gateway } from './Gateway'

type Schema = components['schemas']
type Props = { api: Client<paths>, proof: string, projectId: string }
type Project = Schema['ProjectView']
type Snapshot = Schema['SettingsSnapshot']
type Change = Schema['ProjectChange']
type Preview = Schema['SettingsPreview']
const endpoint = '/api/v1/administration/settings'

export function Settings(props: Props) {
  const [notice, setNotice] = useState('')
  const state = useQuery({
    queryKey: ['settings'],
    retry: false,
    // Do not replace an open draft with a background fetch.
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    queryFn: async () => {
      const result = await props.api.GET(endpoint)
      if (!result.data) throw new Error('Settings unavailable')
      return result.data
    },
  })
  if (state.isError) return <p role="alert">Settings unavailable. <a href="">Reload to check the saved revision</a></p>
  const snapshot = state.data
  if (!snapshot) return <p>Loading settings…</p>
  const project = snapshot.projects.find(item => item.id === props.projectId)
  return <div className="settings">
    <div className="row">
      <h1>Settings</h1>
      <nav aria-label="Projects">{snapshot.projects.map(p =>
        <a key={p.id} href={'?settings=' + encodeURIComponent(p.id)} aria-current={project === p ? 'page' : undefined}>
          {p.name}
        </a>)}</nav>
    </div>
    <p role="status">{notice}</p>
    {project ? <ProjectEditor key={snapshot.revision} {...props} project={project} snapshot={snapshot}
      refresh={async message => {
        await state.refetch()
        setNotice(message)
      }} clear={() => setNotice('')} /> : <p role="alert">Choose a project to view its settings.</p>}
  </div>
}

function draft(snapshot: Snapshot, project: Project): Change {
  return {
    scope: {
      projectId: project.id,
      connectionId: snapshot.connectionId,
      trackerScope: project.trackerScope,
      expectedRevision: snapshot.revision,
    },
    filter: project.filter,
    mappings: project.mappings,
    reads: project.agents.flatMap(a => a.reads),
  }
}

function ProjectEditor({ api, proof, snapshot, project, refresh, clear }: Props & {
  snapshot: Snapshot, project: Project, refresh: (message: string) => Promise<void>, clear: () => void
}) {
  const [saved] = useState(() => draft(snapshot, project))
  const [change, setChange] = useState(saved)
  const [preview, setPreview] = useState<Preview>()
  const [pending, setPending] = useState(false)
  const [error, setError] = useState('')
  const secret = useRef<HTMLInputElement>(null)
  const checklist: [string, boolean][] = [
    ['Shared credential', project.setup.credentialSaved],
    ['Project connection test', project.setup.connectionVerified],
    ['Repository mapping', project.setup.mappingsPresent],
    ['Review filter and permissions', project.setup.settingsReviewed],
  ]

  function edit(next: Change) {
    setPreview(undefined)
    setChange(next)
    setError('')
    clear()
  }

  async function submit(action: 'credential' | 'test' | 'preview' | 'save') {
    clear()
    setError('')
    setPending(true)
    try {
      const path = { project: project.id }
      const header = { 'X-AgentForge': proof }
      const params = { path, header: { ...header, 'Idempotency-Key': crypto.randomUUID() } }
      if (action === 'preview') {
        const result = await api.POST('/api/v1/administration/settings/{project}/preview', {
          params: { path, header }, body: change,
        })
        if (!result.data) throw new Error(result.error?.detail ?? 'Preview failed.')
        setPreview(result.data)
        return
      }
      // Keep the credential out of component state and the mutation cache.
      // Clear the uncontrolled field before awaiting the HTTP response.
      const sendCredential = () => {
        const value = secret.current!.value
        secret.current!.value = ''
        return api.PUT('/api/v1/administration/settings/{project}/credential', {
          params, body: { scope: saved.scope, secret: value },
        })
      }
      const result = action === 'credential' ? await sendCredential()
        : action === 'test' ? await api.POST('/api/v1/administration/settings/{project}/check', { params, body: saved.scope })
          : await api.PUT('/api/v1/administration/settings/{project}', {
            params, body: { change, previewToken: preview!.token },
          })
      if (!result.data) {
        // A different local key can change the checklist without a new revision.
        if (action === 'test' && result.error?.title === 'connection_unavailable') await refresh('')
        throw new Error(result.error?.detail ?? 'Change unconfirmed.')
      }
      await refresh(action === 'credential' ? 'Shared credential saved. Test each project again.'
        : action === 'test' ? project.name + ' connection verified. Agent permissions are unchanged.'
          : project.name + ' settings saved.')
    } catch (e) {
      setPreview(undefined)
      setError(e instanceof Error && !(e instanceof TypeError) ? e.message : 'Change unconfirmed. Check the saved revision.')
    } finally {
      setPending(false)
    }
  }

  return <>
    <section>
      <h2>{project.name} setup</h2>
      <p>Tracker {project.trackerScope} · Project revision {project.revision} · Settings revision {snapshot.revision.split('-')[0]}</p>
      <ul className="checklist">{checklist.map(([label, done]) => <li key={label}>
        <strong>{done ? 'Done' : 'Pending'}</strong> · {label}
      </li>)}</ul>
      <p>Fictional data only. Discovery, schedules and inference are offline.</p>
    </section>

    <section>
      <h2>Shared connection · {snapshot.connectionId}</h2>
      <p>Replacing this credential resets connection tests for all {snapshot.projects.length} projects
        ({snapshot.projects.map(p => p.name).join(', ')}).</p>
      {snapshot.credentialReference && <p>Reference <code>{snapshot.credentialReference}</code></p>}
      <form autoComplete="off" onSubmit={event => { event.preventDefault(); void submit('credential') }}>
        <fieldset disabled={pending || change !== saved}>
          <label>Fictional secret
            <input type="password" ref={secret} autoComplete="off" required minLength={18} maxLength={106}
              pattern="fictional-[a-zA-Z0-9]{8,96}" aria-describedby="fictional-format" />
          </label>
          <p id="fictional-format">Use <code>fictional-</code> followed by 8 to 96 letters or digits. Never enter a real credential.</p>
          <button type="submit">Save shared credential</button>
          <button type="button" disabled={!project.setup.credentialSaved} onClick={() => void submit('test')}>
            Test {project.name} connection
          </button>
        </fieldset>
      </form>
      {change !== saved && <p>Save or discard your draft before changing the connection.</p>}
    </section>

    <section>
      <fieldset disabled={pending}>
        <legend>Repository mappings</legend>
        <p>Use the default target for each mapped repository in {project.name}.</p>
        {snapshot.catalog.map(repo => {
          const mapping = change.mappings.find(m => m.repositoryId === repo.id)
          return <label className="row" key={repo.id}>{repo.name}
            <select value={mapping?.target ?? ''} onChange={event => {
              const target = event.target.value
              const mappings = change.mappings.filter(m => m.repositoryId !== repo.id)
              if (target) mappings.push({ repositoryId: repo.id, target })
              edit({ ...change, mappings })
            }}>
              <option value="">Unmapped</option><option>main</option><option>dev</option>
            </select>
          </label>
        })}
      </fieldset>
      <fieldset disabled={pending}>
        <legend>Issue Finder filter</legend>
        <label className="row">Assignee
          <select value={change.filter.assignee}
            onChange={e => edit({ ...change, filter: { ...change.filter, assignee: e.target.value } })}>
            <option value="AssignedToMe">Assigned to me</option><option value="Anyone">Anyone</option>
          </select>
        </label>
        <label className="row">Issue status
          <select value={change.filter.status}
            onChange={e => edit({ ...change, filter: { ...change.filter, status: e.target.value } })}>
            <option value="Open">Open</option><option value="InProgress">In progress</option><option value="Any">Any</option>
          </select>
        </label>
      </fieldset>
    </section>

    <section>
      <h2>Read permissions · {project.name}</h2>
      <p>Each reader has its own permissions. A read includes search. New actions default to Deny.</p>
      {project.agents.map(({ definition, reads }) =>
        <fieldset disabled={pending} key={definition.id}>
          <legend>{definition.name} · v{definition.version} · {definition.kind}</legend>
          {reads.map(read => {
            const selected = change.reads.find(r => r.agentId === read.agentId && r.action === read.action)!
            const label = read.action === 'ReadTickets' ? 'Read tickets' : 'Read repository contents'
            return <label className="row" key={read.action}>{label} · Saved {read.policy}
              <select value={selected.policy} aria-label={definition.name + ' - ' + label}
                onChange={e => edit({ ...change, reads: change.reads.map(r =>
                  r === selected ? { ...r, policy: e.target.value } : r) })}>
                <option>Deny</option><option>Ask</option><option>Allow</option>
              </select>
            </label>
          })}
        </fieldset>)}
      <button disabled={pending} onClick={() => void submit('preview')}>Preview settings</button>
      <button disabled={pending} className="secondary" onClick={() => edit(saved)}>Discard draft</button>
      {preview && <div className="preview" aria-live="polite">
        <h2>Review changes · {project.name}</h2>
        <p>Filter matches {preview.sampleMatches} of 3 sample tickets.</p>
        <strong>Readers affected by repository access</strong>
        {preview.affectedAgents.length === 0
          ? <p>No reader gains or loses repository access.</p>
          : <ul>{preview.affectedAgents.map(a => <li key={a.agentId}>{a.name} · {a.before} → {a.after}</li>)}</ul>}
        <button disabled={pending} onClick={() => void submit('save')}>Save {project.name} settings</button>
      </div>}
    </section>
    {error && <p className="settings-error" role="alert">{error} <a href="">Reload settings</a></p>}
    {change === saved && !pending && <Gateway api={api} proof={proof} snapshot={snapshot} scope={saved.scope} />}
  </>
}
