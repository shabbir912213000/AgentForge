import { useRef, useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import type { Client } from 'openapi-fetch'
import type { components, paths } from './api'

type Props = { api: Client<paths>, brief?: boolean }
type Entry = components['schemas']['ActivityEntry']
type Filters = NonNullable<paths['/api/v1/operations/activity']['get']['parameters']['query']>
const sources = ['Run', 'Gateway', 'Permission', 'Dispatch', 'Settings', 'Control']
const localTime = (value: string) => new Date(value).toLocaleString(undefined, { timeZoneName: 'short' })

export function Health({ api, brief }: Props) {
  const health = useQuery({
    queryKey: ['health'],
    refetchInterval: 5000,
    queryFn: async ({ signal }) => {
      const result = await api.GET('/api/v1/operations/health', { signal })
      if (!result.data) throw new Error('Health unavailable')
      return result.data
    },
  })
  const data = health.data
  if (health.isError) return <p role="alert">Service health unknown. Check the API connection.</p>
  if (!data) return <p>Checking services…</p>
  const issues = data.services.filter(s => !['Healthy', 'Disabled'].includes(s.status))
  if (brief) return <aside className="hold">
    <strong>{issues.length ? issues.map(s => s.component + ' · ' + s.status).join(' / ') : 'Services healthy'}</strong>
    {' '}<a href="?operations#health">Review health</a>
  </aside>
  return <section aria-labelledby="health" className="health">
    <div className="row">
      <h2 id="health">Service health</h2>
      <button className="secondary" onClick={() => void health.refetch({ cancelRefetch: false })}>Recheck services</button>
    </div>
    <time dateTime={data.checkedAt}>Checked {localTime(data.checkedAt)}</time>
    <p>Pending commands · {data.pendingCommands ?? 'Unknown'}. The browser can reach the API.
      These checks report server conditions and make no model calls.</p>
    {data.services.map(service => <article key={service.component} aria-label={service.component}>
      <div className="row">
        <h3>{service.component}</h3>
        <span className={issues.includes(service) ? 'badge' : 'badge Completed'}>{service.status}</span>
      </div>
      <p><strong>Affected work</strong> · {service.affectedWork}</p>
      <p><strong>Recovery</strong> · {service.recovery}</p>
      <time dateTime={service.checkedAt}>Checked {localTime(service.checkedAt)}</time>
      {service.lastSuccessAt
        ? <time dateTime={service.lastSuccessAt}>Last success {localTime(service.lastSuccessAt)}</time>
        : <small>No successful check recorded</small>}
    </article>)}
  </section>
}

function AuditFilters({ api, apply }: Pick<Props, 'api'> & { apply: (filters: Filters) => void }) {
  const [error, report] = useState('')
  const settings = useQuery({
    queryKey: ['settings'],
    queryFn: async ({ signal }) => {
      const result = await api.GET('/api/v1/administration/settings', { signal })
      if (!result.data) throw new Error('Projects unavailable')
      return result.data
    },
  })

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const field = (name: string) => form.get(name)?.toString() || undefined
    const date = (name: string) => field(name) ? new Date(field(name)!).toISOString() : undefined
    const from = date('from')
    // Keep the reviewed pages stable while new events arrive. Applying again
    // without an explicit end time advances the upper bound to the present.
    const until = date('until') ?? new Date().toISOString()
    if (from && from >= until) return report('Choose a start time before the end of the range.')
    report('')
    apply({ project: field('project'), source: field('source'), from, until, limit: Number(field('limit')) })
  }

  return <form className="filters" onSubmit={submit} onReset={() => { report(''); apply({ limit: 50 }) }}>
    <label>Project<select name="project">
      <option value="">All projects</option>
      {settings.data?.projects.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
    </select></label>
    <label>Source<select name="source">
      <option value="">All sources</option>
      {sources.map(source => <option key={source}>{source}</option>)}
    </select></label>
    <label>From (local time)<input type="datetime-local" name="from" /></label>
    <label>Until (local time)<input type="datetime-local" name="until" /></label>
    <label>Rows per page<select name="limit" defaultValue="50">
      {[10, 50, 100, 200].map(size => <option key={size}>{size}</option>)}
    </select></label>
    <div className="row">
      <button type="submit">Apply filters</button>
      <button type="reset" className="secondary">Reset</button>
    </div>
    {error && <p role="alert">{error}</p>}
  </form>
}

function EventDetails({ item }: { item: Entry }) {
  return <details>
    <summary>Audit references</summary>
    <dl>
      <dt>Event</dt><dd>{item.id}</dd>
      <dt>Actor</dt><dd>{item.actor}</dd>
      {item.reader && <><dt>Reader</dt><dd>{item.reader}</dd></>}
      {item.revision && <><dt>Revision</dt><dd>{item.revision}</dd></>}
      {item.runId && <><dt>Run</dt><dd>{item.runId}</dd></>}
      {item.requestId && <><dt>Request</dt><dd>{item.requestId}</dd></>}
      {item.receiptId && <><dt>Receipt</dt><dd>{item.receiptId}</dd></>}
    </dl>
  </details>
}

export function Activity({ api, brief }: Props) {
  const [filters, setFilters] = useState<Filters>({ limit: brief ? 5 : 50 })
  const [cursors, setCursors] = useState<string[]>([])
  const heading = useRef<HTMLHeadingElement>(null)
  const cursor = cursors.at(-1)
  const history = useQuery({
    queryKey: ['activity', filters, cursor],
    queryFn: async ({ signal }) => {
      const result = await api.GET('/api/v1/operations/activity', { params: { query: { ...filters, cursor } }, signal })
      if (result.response.status === 400) return null
      if (!result.data) throw new Error('Activity unavailable')
      return result.data
    },
  })
  function move(next: string[]) {
    // The default feed is live until paging begins. Pin the upper bound
    // for the return trip as well as for forward cursor requests.
    if (next.length && !filters.until) setFilters({ ...filters, until: new Date().toISOString() })
    setCursors(next)
    heading.current?.focus()
  }

  const data = history.data
  return <section className="audit" aria-labelledby="audit">
    <div className="row">
      <h2 id="audit" ref={heading} tabIndex={-1}>{brief ? 'Recent activity' : 'Audit history'}</h2>
      {brief && <a href="?operations#audit">Search audit history</a>}
    </div>
    {!brief && <AuditFilters api={api} apply={next => { setFilters(next); move([]) }} />}
    {filters.until && <p>Through {localTime(filters.until)}. Apply filters again to update this view.</p>}
    {history.isPending && <p>Loading activity…</p>}
    {history.isError && <p role="alert">Activity unavailable. Check the API connection.</p>}
    {data === null && <p role="alert">This page is unavailable. Reset the filters to start again.</p>}
    {data && <div aria-live="polite">
      {!data.items.length && <p>No activity in this view.</p>}
      {data.items.map(item => <article key={[item.source, item.id, item.action].join(':')} aria-label={item.source + ' · ' + item.action}>
        <div className="row">
          <strong>{item.source} · {item.action}</strong>
          <strong>{item.outcome}</strong>
        </div>
        <p>{item.project ?? 'Installation'}{item.targetProject && item.targetProject !== item.project && ' → ' + item.targetProject}
          {item.resource && ' · ' + item.resource}{item.reason && ' · ' + item.reason}</p>
        <time dateTime={item.recordedAt}>{localTime(item.recordedAt)}</time>
        {item.source === 'Run' && item.receiptId && <a href={'?receipt=' + encodeURIComponent(item.receiptId)}>Open run receipt</a>}
        {item.runId && (item.source === 'Permission' || item.source === 'Dispatch') &&
          <a href={'?inbox&runId=' + encodeURIComponent(item.runId)}>Review permission history</a>}
        {!brief && <EventDetails item={item} />}
      </article>)}
    </div>}
    {!brief && <div className="row paging">
      <button className="secondary" disabled={!cursor} onClick={() => move(cursors.slice(0, -1))}>Newer events</button>
      <span>Page {cursors.length + 1}</span>
      <button disabled={!data?.nextCursor} onClick={() => move([...cursors, data!.nextCursor!])}>Older events</button>
    </div>}
  </section>
}
