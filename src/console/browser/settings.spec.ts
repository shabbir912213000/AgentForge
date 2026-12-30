import { test, expect } from '@playwright/test'
import { execFileSync } from 'node:child_process'
import { randomUUID } from 'node:crypto'
import type { components } from '../src/api'

test('direct setup checks the operator connection and reviews repository access before saving', async ({ page }) => {
  const urls: string[] = []
  page.on('request', request => urls.push(request.url()))
  await page.goto('/')
  const code = execFileSync('pwsh', ['-NoProfile', '-File', 'deploy/fixture.ps1', 'sign-in'], {
    cwd: process.env.TEST_ROOT,
    encoding: 'utf8',
  }).split(/\r?\n/)[0]
  await page.getByLabel('Sign-in code').evaluate((input: HTMLInputElement, value) => { input.value = value }, code)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.getByRole('link', { name: 'Settings' }).click()
  await expect(page.getByRole('heading', { name: 'Storefront setup' })).toBeVisible()
  const secret = page.getByLabel('Fictional secret')
  const canary = 'fictional-' + randomUUID().replaceAll('-', '')
  await expect(secret).toHaveAttribute('type', 'password')
  await secret.evaluate((input: HTMLInputElement, value) => { input.value = value }, canary)
  await page.getByRole('button', { name: 'Save shared credential' }).click()
  await expect(page.getByRole('status')).toContainText('Shared credential saved')
  expect(await secret.evaluate((input: HTMLInputElement) => input.value === '')).toBe(true)
  const check = page.getByRole('button', { name: 'Test Storefront connection' })
  await check.click()
  await expect(page.getByRole('status')).toContainText('Storefront connection verified')
  await expect(page.getByText('Done · Project connection test')).toBeVisible()

  // Simulate a key change while Settings stays open. The revision is unchanged.
  const settings = '**/api/v1/administration/settings'
  await page.route(settings + '/storefront/check', route => route.fulfill({
    status: 409, json: { title: 'connection_unavailable', detail: 'Check the local key.' },
  }), { times: 1 })
  await page.route(settings, async route => {
    const response = await route.fetch()
    const snapshot: components['schemas']['SettingsSnapshot'] = await response.json()
    for (const project of snapshot.projects) project.setup.connectionVerified = false
    await route.fulfill({ response, json: snapshot })
  }, { times: 1 })
  await check.click()
  await expect(page.getByRole('alert')).toContainText('Check the local key.')
  await expect(page.getByText('Pending · Project connection test')).toBeVisible()
  await check.click()
  await expect(page.getByText('Done · Project connection test')).toBeVisible()
  const reader = page.getByLabel('Repository scanning - Read repository contents')
  await expect(reader).toHaveValue('Deny')
  const stale = await page.context().newPage()
  // Keep the second tab on its reviewed revision until the server rejects
  // the stale submission. SignalR may refresh it before the click otherwise.
  const reviewed = await stale.request.get('/api/v1/administration/settings')
  await stale.route(settings, route => route.fulfill({ response: reviewed }))
  await stale.goto(page.url())
  await stale.getByRole('button', { name: 'Preview settings' }).click()
  const saveName = 'Save Storefront settings'
  await expect(stale.getByRole('button', { name: saveName })).toBeVisible()

  const save = page.getByRole('button', { name: saveName })
  const preview = page.getByRole('button', { name: 'Preview settings' })
  const ledger = page.getByRole('combobox', { name: 'Ledger', exact: true })
  await ledger.selectOption('dev')
  await page.getByLabel('Assignee').selectOption('Anyone')
  await reader.selectOption('Ask')
  await expect(save).toHaveCount(0)
  await preview.focus()
  await page.keyboard.press('Enter')
  await expect(page.getByText('Repository scanning · Deny → Ask')).toBeVisible()
  await expect(page.getByText('Filter matches 2 of 3 sample tickets.')).toBeVisible()
  await reader.selectOption('Allow')
  await expect(save).toHaveCount(0)
  await preview.click()
  await expect(page.getByText('Repository scanning · Deny → Allow')).toBeVisible()
  await save.click()
  await expect(page.getByRole('status')).toContainText('Storefront settings saved')
  const rejected = stale.waitForResponse(response => response.request().method() === 'PUT')
  await stale.getByRole('button', { name: saveName }).click()
  expect((await rejected).status()).toBe(409)
  await stale.unroute(settings)
  await expect(stale.getByRole('alert')).toContainText('latest revision')
  await stale.close()
  await page.reload()
  await expect(page.getByText('Done · Project connection test')).toBeVisible()
  await expect(ledger).toHaveValue('dev')
  await expect(reader).toHaveValue('Allow')
  await page.getByRole('link', { name: 'Finance' }).click()
  await expect(page.getByText('Pending · Project connection test')).toBeVisible()
  await expect(ledger).toHaveValue('main')
  await expect(reader).toHaveValue('Deny')

  await page.getByRole('link', { name: 'Storefront' }).click()
  await ledger.selectOption('')
  await page.getByLabel('Assignee').selectOption('AssignedToMe')
  await reader.selectOption('Deny')
  await preview.click()
  await save.click()
  await expect(page.getByRole('status')).toContainText('Storefront settings saved')
  const stored = await page.evaluate(() => JSON.stringify([localStorage, sessionStorage, history.state, document.body.innerHTML]))
  expect([canary, code].some(value => [stored, ...urls].some(text => text.includes(value)))).toBe(false)
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})
