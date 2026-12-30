import { test, expect, type Page } from '@playwright/test'
import { existsSync, writeFileSync } from 'node:fs'
import { execFileSync } from 'node:child_process'

async function signIn(page: Page) {
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Sign in to AgentForge' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Start run' })).toHaveCount(0)
  const code = execFileSync('pwsh', ['-NoProfile', '-File', 'deploy/fixture.ps1', 'sign-in'], {
    cwd: process.env.TEST_ROOT,
    encoding: 'utf8',
  }).split(/\r?\n/)[0]
  const input = page.getByLabel('Sign-in code')
  await input.fill('invalid')
  await page.keyboard.press('Enter')
  await expect(page.getByRole('alert')).toContainText('Code invalid or expired')
  await expect(input).toHaveValue('')
  // Keep the code out of Playwright action names and failure traces.
  await input.evaluate((field: HTMLInputElement, value) => { field.value = value }, code)
  await page.getByRole('button', { name: 'Sign in' }).click()
  return code
}

test('a dropped start response and a reload preserve the receipt and wait', async ({ page }) => {
  const urls: string[] = []
  page.on('request', request => urls.push(request.url()))
  const code = await signIn(page)
  const keys: string[] = []
  await page.route('**/api/v1/runs', async route => {
    keys.push(route.request().headers()['idempotency-key'])
    if (keys.length === 1) {
      const committed = await route.fetch()
      expect(committed.status()).toBe(202)
      return route.abort()
    }
    await route.continue()
  })
  const start = page.getByRole('button', { name: 'Start run' })
  await expect(start).toBeEnabled()
  const cookie = (await page.context().cookies()).find(item => item.name === 'AgentForge.Session')
  expect(cookie?.httpOnly).toBe(true)
  expect(cookie?.sameSite).toBe('Strict')
  expect(await page.evaluate(() => document.cookie.includes('AgentForge.Session'))).toBe(false)
  await start.focus()
  await expect(start).toBeFocused()
  await page.keyboard.press('Enter')
  await expect(page.getByRole('alert')).toBeVisible()
  await page.reload()
  await page.getByRole('button', { name: 'Retry start' }).click()
  await expect(page.getByRole('status')).toHaveText('Waiting', { timeout: 15000 })
  expect(keys).toHaveLength(2)
  expect(keys[0]).toBeTruthy()
  expect(keys[0]).toBe(keys[1])
  const saved = page.url()
  const handshake = process.env.RESTART_HANDSHAKE
  if (handshake) {
    writeFileSync(handshake, 'waiting')
    await expect.poll(() => existsSync(handshake + '.ready'), { timeout: 30000 }).toBe(true)
  }
  await page.reload()
  await expect(page.getByText(/Wait revision 1/)).toBeVisible()
  await page.route('**/api/v1/runs/*/resume', async route => {
    const response = await route.fetch()
    expect(response.status()).toBe(202)
    await route.abort()
  })
  await page.getByRole('button', { name: 'Resume run' }).click()
  await expect(page.getByRole('status')).toHaveText('Completed', { timeout: 15000 })
  await expect(page.getByRole('alert')).toHaveCount(0)
  await page.goto(saved)
  await expect(page.getByText('Start · Applied')).toHaveCount(1)
  await expect(page.getByText('Resume · Applied')).toHaveCount(1)
  await expect(page.getByRole('listitem')).toHaveCount(2)
  const assets = urls.filter(url => new URL(url).pathname.startsWith('/assets/'))
  expect(assets.length).toBeGreaterThan(0)
  const stored = await page.evaluate(() => JSON.stringify([localStorage, sessionStorage, history.state]))
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
  expect((await page.request.get(assets[0])).status()).toBe(401)
  await page.goto(saved)
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
  await expect(page.getByText('Outcome history')).toHaveCount(0)
  expect([code, cookie!.value].some(secret => [stored, ...urls].some(value => value.includes(secret)))).toBe(false)
})

test('recover a dropped start through activity, then deliberately start a separate run', async ({ page }) => {
  await signIn(page)
  const keys: string[] = []
  let receipt = ''
  await page.route('**/api/v1/runs', async route => {
    keys.push(route.request().headers()['idempotency-key'])
    if (keys.length > 1) return route.continue()
    const committed = await route.fetch()
    expect(committed.status()).toBe(202)
    receipt = (await committed.json()).operationId
    await route.abort()
  })
  await page.getByRole('button', { name: 'Start run' }).click()
  await expect(page.getByRole('alert')).toBeVisible()
  await page.reload()
  await expect(page.getByRole('button', { name: 'Retry start' })).toBeVisible()
  const recent = page.getByRole('region', { name: 'Recent activity' })
  await recent.locator(`a[href="?receipt=${receipt}"]`).click()
  await expect(page.getByRole('status')).toHaveText('Waiting', { timeout: 15000 })
  const original = await page.getByText(/^Run ID /).textContent()
  await page.getByRole('button', { name: 'Resume run' }).click()
  await expect(page.getByRole('status')).toHaveText('Completed', { timeout: 15000 })
  await page.getByRole('link', { name: 'Start another run' }).click()
  await expect(page.getByRole('button', { name: 'Retry start' })).toBeVisible()
  expect(keys).toHaveLength(1)
  await page.getByRole('button', { name: 'Start new run' }).click()
  await expect(page.getByRole('status')).toHaveText('Waiting', { timeout: 15000 })
  expect(keys).toHaveLength(2)
  expect(keys[1]).toBeTruthy()
  expect(keys[1]).not.toBe(keys[0])
  expect(await page.getByText(/^Run ID /).textContent()).not.toBe(original)
  await page.getByRole('button', { name: 'Resume run' }).click()
  await expect(page.getByRole('status')).toHaveText('Completed', { timeout: 15000 })
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})
