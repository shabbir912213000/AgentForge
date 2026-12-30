import { test, expect, type Page } from '@playwright/test'
import { execFileSync } from 'node:child_process'
import type { components } from '../src/api'

const settings = '**/api/v1/administration/settings'
const activity = '**/api/v1/operations/activity?*'
const connection = (page: Page) => page.getByRole('complementary', { name: 'Connection' })

async function signIn(page: Page) {
  await page.goto('/')
  const code = execFileSync('pwsh', ['-NoProfile', '-File', 'deploy/fixture.ps1', 'sign-in'], {
    cwd: process.env.TEST_ROOT, encoding: 'utf8',
  }).split(/\r?\n/)[0]
  await page.getByLabel('Sign-in code').evaluate((input: HTMLInputElement, value) => { input.value = value }, code)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('heading', { name: 'Home' })).toBeVisible()
}

// The stopped worker has one new run plus any earlier pending commands.
test('@views a stopped worker leaves the API, receipt and audit available', async ({ page }) => {
  await signIn(page)
  await expect(connection(page)).toContainText('Live updates')
  await expect(page.getByText(/Worker · Unavailable/)).toBeVisible()
  await page.getByRole('link', { name: 'Operations', exact: true }).click()
  const health = page.getByRole('region', { name: 'Service health' })
  const worker = health.getByRole('article', { name: 'Worker' })
  await expect(worker).toContainText('Unavailable')
  await expect(worker).toContainText('Affected work')
  await expect(worker).toContainText('Recovery')
  await expect(health.getByRole('article', { name: 'API' })).toContainText('Healthy')
  const response = await page.request.get('/api/v1/operations/health')
  await expect(response).toBeOK()
  const snapshot: components['schemas']['HealthSnapshot'] = await response.json()
  expect(Number(snapshot.pendingCommands)).toBeGreaterThan(0)
  await expect(health).toContainText(`Pending commands · ${snapshot.pendingCommands}.`)
  await expect(connection(page)).toContainText('Live updates')
  const audit = page.getByRole('region', { name: 'Audit history' })
  await audit.getByLabel('Source').selectOption('Run')
  await audit.getByRole('button', { name: 'Apply filters' }).click()
  await audit.getByRole('link', { name: 'Open run receipt' }).first().click()
  await expect(page.getByRole('status')).toHaveText('Queued')
  await page.reload()
  await expect(page.getByText('Start · Pending')).toBeVisible()
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})

test('@views keyboard filtering and paging keep the reviewed set during insertions', async ({ page }) => {
  await signIn(page)
  await page.getByRole('link', { name: 'Search audit history' }).click()
  const audit = page.getByRole('region', { name: 'Audit history' })
  await audit.getByLabel('Project').selectOption('storefront')
  await audit.getByLabel('Source').selectOption('Gateway')
  await audit.getByLabel('Rows per page').selectOption('10')
  const insert = '<img src="/unexpected">[open](https://invalid.example)'
  await page.route(activity, async route => {
    const response = await route.fetch()
    const data: components['schemas']['ActivityPage'] = await response.json()
    if (data.items.length) data.items[0].reason = insert
    await route.fulfill({ response, json: data })
  })
  const apply = audit.getByRole('button', { name: 'Apply filters' })
  await apply.focus()
  await page.keyboard.press('Enter')
  const rows = audit.getByRole('article')
  await expect(rows).toHaveCount(10)
  await expect(rows.first()).toContainText(insert)
  await expect(audit.locator('img, a')).toHaveCount(0)
  await expect(audit.getByRole('heading')).toBeFocused()
  const ids = () => rows.locator('dl dd:first-of-type').allTextContents()
  const first = await ids()
  expect(new Set(first).size).toBe(10)
  expect(page.url()).not.toContain('storefront')

  const other = await page.context().newPage()
  await other.goto('/?settings=storefront')
  const simulator = other.getByRole('region', { name: 'Simulate a read' })
  await simulator.getByRole('combobox', { name: 'Reader', exact: true }).selectOption('analyzer')
  await simulator.getByRole('button', { name: 'Check read access' }).click()
  await expect(simulator).toContainText('Deny · Native')
  await other.close()
  await page.bringToFront()
  await audit.getByRole('button', { name: 'Older events' }).click()
  await expect(audit.getByText('Page 2')).toBeVisible()
  await expect(rows.first()).toBeVisible()
  const second = await ids()
  expect(second.length).toBeGreaterThan(0)
  expect(second.some(id => first.includes(id))).toBe(false)
  await audit.getByRole('button', { name: 'Newer events' }).click()
  await expect.poll(ids).toEqual(first)
  await apply.click()
  await expect(rows).toHaveCount(10)
  await expect.poll(async () => (await ids()).slice(1)).toEqual(first.slice(0, -1))
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})

test('@views restoring a changed project retains the safe draft and withdraws the previous review', async ({ page }) => {
  await signIn(page)
  await page.getByRole('link', { name: 'Settings', exact: true }).click()
  const assignee = page.getByLabel('Assignee')
  const draft = await assignee.inputValue() === 'Anyone' ? 'AssignedToMe' : 'Anyone'
  await assignee.selectOption(draft)
  await page.getByRole('button', { name: 'Preview settings' }).click()
  const save = page.getByRole('button', { name: 'Save Storefront settings' })
  await expect(save).toBeVisible()
  const writes: string[] = []
  page.on('request', request => { if (request.method() !== 'GET') writes.push(request.method()) })
  await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pagehide', { persisted: true })))
  // Model another tab changing the saved policy while this page is frozen.
  await page.route(settings, async route => {
    const response = await route.fetch()
    const snapshot: components['schemas']['SettingsSnapshot'] = await response.json()
    snapshot.revision = 'changed-settings'
    const project = snapshot.projects.find(p => p.id === 'storefront')!
    const agent = project.agents.find(a => a.definition.id === 'analyzer')!
    agent.reads.find(r => r.action === 'ReadRepository')!.policy = 'Ask'
    await route.fulfill({ response, json: snapshot })
  })
  await page.evaluate(() => window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true })))
  await expect(page.getByRole('alert')).toContainText('latest revision')
  await expect(page.getByText('Read repository contents · Saved Ask')).toBeVisible()
  await expect(assignee).toHaveValue(draft)
  await expect(save).toHaveCount(0)
  await expect(page.getByRole('button', { name: 'Preview settings' })).toBeDisabled()
  await page.getByRole('button', { name: 'Load latest revision' }).click()
  await expect(page.getByLabel('Implementation Analyzer - Read repository contents')).toHaveValue('Ask')
  expect(writes).toEqual([])
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})

test('@views malformed Inbox run links offer recovery without polling an invalid filter', async ({ page }) => {
  await signIn(page)
  const invalid: string[] = []
  page.on('request', request => {
    if (request.url().includes('/permissions?runId=')) invalid.push(request.url())
  })
  await page.goto('/?inbox&runId=bad')
  await expect(page.getByRole('alert')).toContainText('Invalid run ID')
  await expect(connection(page)).toContainText('Live updates')
  await page.getByRole('link', { name: 'Show all runs' }).click()
  await expect(page.getByRole('heading', { name: 'Inbox' })).toBeVisible()
  expect(invalid).toEqual([])
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})

test('@views an offline browser hint still allows authorized loopback HTTP', async ({ page }) => {
  await signIn(page)
  await page.addInitScript(() => Object.defineProperty(navigator, 'onLine', { value: false }))
  await page.goto('/?settings=storefront')
  const assignee = page.getByLabel('Assignee')
  await expect(assignee).toBeVisible()
  await page.evaluate(() => window.dispatchEvent(new Event('offline')))
  await expect(assignee).toBeHidden()
  await page.getByRole('button', { name: 'Check again' }).click()
  await expect(assignee).toBeVisible()
  expect(await page.evaluate(() => navigator.onLine)).toBe(false)
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})

test('@views HTTP refresh preserves edits and focus, masks offline and rechecks on restore', async ({ page }) => {
  await page.routeWebSocket('**/api/v1/updates', socket => socket.close())
  await signIn(page)
  await page.getByRole('link', { name: 'Settings', exact: true }).click()
  await expect(connection(page)).toContainText('Refreshing over HTTP')
  const assignee = page.getByLabel('Assignee')
  const secret = page.getByLabel('Fictional secret')
  await secret.evaluate((input: HTMLInputElement) => { input.value = 'fictional-12345678' })
  const draft = await assignee.inputValue() === 'Anyone' ? 'AssignedToMe' : 'Anyone'
  await assignee.selectOption(draft)
  await assignee.focus()
  const writes: string[] = []
  page.on('request', request => { if (request.method() !== 'GET') writes.push(request.method()) })
  await page.waitForResponse(settings)
  await expect(assignee).toBeFocused()
  await expect(assignee).toHaveValue(draft)
  await page.context().setOffline(true)
  await expect(page.getByRole('alert')).toContainText('Data is stale and hidden')
  await expect(assignee).toBeHidden()
  await expect(page.locator('main')).toBeHidden()
  await page.context().setOffline(false)
  await expect(assignee).toBeVisible({ timeout: 12000 })
  await expect(assignee).toHaveValue(draft)
  await expect(secret).toHaveValue('')

  // A frozen background tab can resume without a page navigation. Assert
  // that the DOM was masked inside the freeze event, before React can render.
  expect(await page.evaluate(() => {
    document.dispatchEvent(new Event('freeze'))
    return !!document.querySelector('main')?.closest('[hidden][inert]')
  })).toBe(true)
  await expect(page.locator('main')).toBeHidden()
  let release!: () => void
  const blocked = new Promise<void>(resolve => { release = resolve })
  await page.route(settings, async route => {
    await blocked
    await route.continue()
  }, { times: 1 })
  const checking = page.waitForRequest(settings)
  const session = page.waitForResponse('**/api/v1/session')
  await page.evaluate(() => document.dispatchEvent(new Event('resume')))
  expect((await session).ok()).toBe(true)
  await checking
  await expect(connection(page)).toContainText('Checking access')
  await expect(assignee).toBeHidden()
  release()
  await expect(assignee).toBeVisible()
  await expect(assignee).toHaveValue(draft)
  expect(writes).toEqual([])

  await page.route(settings + '/storefront/preview', route => route.fulfill({
    status: 409, json: { title: 'settings_stale', detail: 'Reload the latest revision.' },
  }))
  await page.getByRole('button', { name: 'Preview settings' }).click()
  await expect(page.getByRole('alert')).toContainText('latest revision')
  await page.waitForResponse(settings)
  await expect(assignee).toHaveValue(draft)
  expect(writes).toEqual(['POST'])
  await page.route(settings, route => route.fulfill({ status: 403, json: {} }))
  await expect(connection(page)).toContainText('Access denied', { timeout: 12000 })
  await expect(page.locator('main')).toHaveCount(0)
  await page.unroute(settings)
  await page.getByRole('link', { name: 'Check access again' }).click()
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})
