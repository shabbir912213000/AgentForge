import { test, expect } from '@playwright/test'
import { execFileSync } from 'node:child_process'

// The gateway acceptance test has configured Storefront only. No state changes
// to settings or credentials are needed to inspect these saved permissions.
test('@gateway an operator checks access without inference', async ({ page }) => {
  await page.goto('/')
  const code = execFileSync('pwsh', ['-NoProfile', '-File', 'deploy/fixture.ps1', 'sign-in'], {
    cwd: process.env.TEST_ROOT,
    encoding: 'utf8',
  }).split(/\r?\n/)[0]
  await page.getByLabel('Sign-in code').evaluate((input: HTMLInputElement, value) => { input.value = value }, code)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await page.getByRole('link', { name: 'Settings' }).click()
  const region = page.getByRole('region', { name: 'Simulate a read' })
  const reader = region.getByRole('combobox', { name: 'Reader', exact: true })
  await reader.selectOption('analyzer')
  const operation = region.getByRole('combobox', { name: 'Operation', exact: true })
  const repo = region.getByRole('combobox', { name: 'Repository', exact: true })
  const check = region.getByRole('button', { name: 'Check read access' })
  await repo.selectOption('r1')
  await check.focus()
  await page.keyboard.press('Enter')
  await expect(region.getByText('Allow · Native · Adapter calls 1')).toBeVisible()
  await expect(region.getByText('Portal · <strong>Checkout</strong>', { exact: false })).toBeVisible()
  await expect(region.locator('p strong')).toHaveCount(0)
  await region.getByText('Audit reference').click()
  await expect(region.locator('details p')).toContainText(/Trace [a-f0-9]{32}/)

  await repo.selectOption('r3')
  await expect(region.getByText(/Checkout/)).toHaveCount(0)
  await operation.selectOption('RepositorySearch')
  await check.click()
  await expect(region.getByText('Ask · MCP · Adapter calls 0')).toBeVisible()
  await expect(region.getByText(/belongs to another project/)).toBeVisible()
  await reader.selectOption('scanner')
  await check.click()
  await expect(region.getByText('Deny · MCP · Adapter calls 0')).toBeVisible()
  await expect(region.getByText(/Journal entries/)).toHaveCount(0)
  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})
