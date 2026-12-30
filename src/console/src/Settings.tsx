import { useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import type { Client } from 'openapi-fetch'
import type { paths, components } from './api'
import { Gateway } from './Gateway'

type Schema = components['schemas']
type Props = { api: Client<paths>, proof: string, projectId: string, generation: number }
type Project = Schema['ProjectView']
type Snapshot = Schema['SettingsSnapshot']
type Change = Schema['ProjectChange']
type Preview = Schema['SettingsPreview']
const endpoint = '/api/v1/administration/settings'

export function Settings(props: Props) {
  const [notice, setNotice] = useState('')
  const [editor, reset] = useState(0)
  const state = useQuery({
    queryKey: ['settings'],
    queryFn: async ({ signal }) => {
      const result = await props.api.GET(endpoint, { signal })
      if (!result.data) throw new Error('Settings unavailable')
      return result.data
    },
  })
  const snapshot = state.data
  if (state.isError && !snapshot) return <p role="alert">Settings unavailable. <a href="">Reload to check the saved revision</a></p>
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
    {project ? <ProjectEditor key={editor} {...props} snapshot={snapshot} discard={() => reset(n => n + 1)}
      refresh={async message => {
        // A poll started before the write cannot confirm the committed state.
        await state.refetch()
        setNotice(message)
        if (message) reset(n => n + 1)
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

function ProjectEditor({ api, proof, generation, snapshot, projectId, refresh, clear, discard }: Props & {
  snapshot: Snapshot, refresh: (message: string) => Promise<void>, clear: () => void, discard: () => void
}) {
  // Keep the reviewed revision with the edit. Saved permissions, credential
  // status and the catalog must always come from the latest authorized GET.
  const [editing, setEditing] = useState<Change>()
  const project = snapshot.projects.find(p => p.id === projectId)!
  const saved = draft(snapshot, project)
  const change = editing ?? saved
  const stale = change.scope.expectedRevision !== snapshot.revision
  const [review, setReview] = useState<{ generation: number, preview: Preview }>()
  const preview = !stale && review?.generation === generation ? review.preview : undefined
  const connection = [generation, snapshot.revision, snapshot.credentialReference, project.setup.connectionVerified].join(':')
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
    setReview(undefined)
    setEditing(next)
    setError('')
    clear()
  }

  async function submit(action: 'credential' | 'test' | 'preview' | 'save') {
    if (stale) return
    clear()
    setError('')
    setPending(true)
    try {
      const path = { project: project.id }
      const header = { 'X-AgentForge': proof }
      const params = { path, header: { ...header, 'Idempotency-Key': crypto.randomUUID() } }
      if (action === 'preview') {
        setEditing(change)
        const result = await api.POST('/api/v1/administration/settings/{project}/preview', {
          params: { path, header }, body: change,
        })
        if (!result.data) throw new Error(result.error?.detail ?? 'Preview failed.')
        setReview({ generation, preview: result.data })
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
        // A 409 also refreshes the checklist through session recovery.
        throw new Error(result.error?.detail ?? 'Change unconfirmed.')
      }
      await refresh(action === 'credential' ? 'Shared credential saved. Test each project again.'
        : action === 'test' ? project.name + ' connection verified. Agent permissions are unchanged.'
          : project.name + ' settings saved.')
    } catch (e) {
      setReview(undefined)
      setError(e instanceof Error && !(e instanceof TypeError) ? e.message : 'Change unconfirmed. Check the saved revision.')
    } finally {
      setPending(false)
    }
  }

  return <>
    {stale && <p role="alert" className="settings-error">
      Settings changed. The draft shows your earlier selections alongside the current saved permissions.
      Discard it to edit the latest revision.
      {' '}<button onClick={discard}>Load latest revision</button>
    </p>}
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
        <fieldset disabled={pending || !!editing}>
          <label>Fictional secret
            <input key={connection} type="password" ref={secret} autoComplete="off" required minLength={18} maxLength={106}
              pattern="fictional-[a-zA-Z0-9]{8,96}" aria-describedby="fictional-format" />
          </label>
          <p id="fictional-format">Use <code>fictional-</code> followed by 8 to 96 letters or digits. Never enter a real credential.</p>
          <button type="submit">Save shared credential</button>
          <button type="button" disabled={!project.setup.credentialSaved} onClick={() => void submit('test')}>
            Test {project.name} connection
          </button>
        </fieldset>
      </form>
      {editing && <p>Save or discard your draft before changing the connection.</p>}
    </section>

    <section>
      <fieldset disabled={pending || stale}>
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
      <fieldset disabled={pending || stale}>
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
        <fieldset disabled={pending || stale} key={definition.id}>
          <legend>{definition.name} · v{definition.version} · {definition.kind}</legend>
          {reads.map(read => {
            const selected = change.reads.find(r => r.agentId === read.agentId && r.action === read.action) ?? read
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
      <button disabled={pending || stale} onClick={() => void submit('preview')}>Preview settings</button>
      <button disabled={pending} className="secondary" onClick={() => { clear(); discard() }}>Discard draft</button>
      {preview && <div className="preview" aria-live="polite">
        <h2>Review changes · {project.name}</h2>
        <p>Filter matches {preview.sampleMatches} of 3 sample tickets.</p>
        <strong>Readers affected by repository access</strong>
        {preview.affectedAgents.length === 0
          ? <p>No reader gains or loses repository access.</p>
          : <ul>{preview.affectedAgents.map(a => <li key={a.agentId}>{a.name} · {a.before} → {a.after}</li>)}</ul>}
        <button disabled={pending} onClick={() => void submit('save')}>
          Save {project.name} settings
        </button>
      </div>}
    </section>
    {error && !stale && <p className="settings-error" role="alert">{error} <a href="">Reload settings</a></p>}
    {!editing && !pending && <Gateway key={connection}
      api={api} proof={proof} snapshot={snapshot} scope={saved.scope} />}
  </>
}
