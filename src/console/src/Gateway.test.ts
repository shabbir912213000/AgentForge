import { expect, test } from 'vitest'
import type { components } from './api'
import { retainsRunEvidence } from './Gateway'

type Schema = components['schemas']
const action = 'ReadRepository'
const ledger = { resourceId: 'r3', revision: 'main-v1', content: 'Ledger' }
const group: Schema['PermissionGroup'] = {
  projectId: 'storefront', runId: 'run', ticket: 'STORE-1', readerId: 'analyzer', readerName: 'Analyzer',
  connection: 'fictional', ended: false, stale: false, requests: [],
}

function grant(id: string, resource = 'r3', targetProject = 'finance'): Schema['PermissionItem'] {
  const current = { id, state: 'Granted', choice: 'Run', at: '2026-01-01T00:00:00Z',
    until: null, commandId: null, source: null, explicitlySelected: true }
  return { id: id + '-ask', operation: 'Repository', action, targetProject, resource, resourceName: resource,
    revision: 'main-v1', reason: 'permission_required', currentPolicy: 'Ask', impact: '', deadline: current.at,
    current, dispatch: null, history: [current] }
}

function revoke(item: Schema['PermissionItem']) {
  const current = { ...item.current, id: item.id + '-revoke', state: 'Revoked', choice: 'Revoke', source: item.current.id }
  return { ...item, current, history: [...item.history, current] }
}

test('a replacement Ledger grant can show its own evidence but cannot retain earlier evidence', () => {
  const fresh = { ...grant('second'), operation: 'RepositorySearch' }
  const inbox = { ...group, requests: [fresh, revoke(grant('first'))] }
  expect(retainsRunEvidence(inbox, 'second', action, ledger)).toBe(true)
  expect(retainsRunEvidence(inbox, 'first', action, ledger)).toBe(false)
  expect(retainsRunEvidence(inbox, undefined, action, ledger)).toBe(false)
  expect(retainsRunEvidence({ ...inbox, ended: true }, 'second', action, ledger)).toBe(false)
  expect(retainsRunEvidence({ ...inbox, stale: true }, 'second', action, ledger)).toBe(false)
})

test('revoking a covered target withdraws it only under its original grant', () => {
  const portal = grant('portal', 'r1', 'storefront')
  const order = grant('orders', 'r2', 'storefront')
  const covered = { ...order.current, choice: 'Covered', source: portal.current.id }
  const withdrawn = revoke({ ...order, current: covered, history: [covered] })
  const inbox = { ...group, requests: [portal, withdrawn, grant('new', 'r2', 'storefront')] }
  const orders = { resourceId: 'r2', revision: 'main-v1', content: 'Orders' }
  expect(retainsRunEvidence(inbox, 'portal', action, orders)).toBe(false)
  expect(retainsRunEvidence(inbox, 'new', action, orders)).toBe(true)
  expect(retainsRunEvidence(inbox, 'portal', action, { ...orders, resourceId: 'r1' })).toBe(true)
})
