import { test, expect } from '@playwright/test'
import { existsSync, writeFileSync } from 'node:fs'

test('a dropped start response and a reload preserve the receipt and wait', async ({ page }) => {
  await page.goto('/')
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
  await start.focus()
  await expect(start).toBeFocused()
  await page.keyboard.press('Enter')
  await expect(page.getByRole('alert')).toBeVisible()
  await page.reload()
  await start.click()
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
})
