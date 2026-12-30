import { test, expect } from '@playwright/test'
import { execFileSync } from 'node:child_process'

// The acceptance fixture provides one active read and a second run waiting for permission.
test('@controls overlapping holds, revocation and a late result', async ({ page }) => {
  const active = process.env.CONTROLS_RUN_ID!
  const pending = process.env.CONTROLS_QUEUED_RUN_ID!
  expect(active).toBeTruthy()
  expect(pending).toBeTruthy()
  await page.goto('/')
  const code = execFileSync('pwsh', ['-NoProfile', '-File', 'deploy/fixture.ps1', 'sign-in'], {
    cwd: process.env.TEST_ROOT,
    encoding: 'utf8',
  }).split(/\r?\n/)[0]
  await page.getByLabel('Sign-in code').evaluate((input: HTMLInputElement, value) => { input.value = value }, code)
  const button = (name: string) => page.getByRole('button', { name, exact: true })
  const operations = page.getByRole('link', { name: 'Operations', exact: true })
  const read = (state: string, run: string) => page.getByRole('list', { name: state + ' reads' })
    .getByRole('listitem').filter({ hasText: run })
  await button('Sign in').click()
  await operations.click()
  await expect(read('Active', active)).toContainText('Slot reserved · 2 available copies')
  await button('Pause dispatch · Installation').focus()
  await page.keyboard.press('Enter')
  await expect(button('Preview release · Installation')).toBeVisible()
  for (const name of ['Storefront', 'Analysis']) {
    await button('Pause dispatch · ' + name).click()
    await expect(button('Preview release · ' + name)).toBeVisible()
  }

  await page.goto('/?inbox&runId=' + pending)
  await expect(page.getByText(/Dispatch paused ·/)).toBeVisible()
  await page.getByLabel('Select all displayed pending requests').check()
  await page.getByLabel(/Simulate a delayed response/).check()
  await button('Allow once').click()
  await expect(page.getByText(/Decision recorded/)).toBeVisible()
  await operations.click()
  const queued = read('Queued', pending)
  for (const scope of ['Installation', 'Storefront', 'Analysis']) await expect(queued).toContainText(scope)
  await button('Apply emergency hold').click()
  await expect(page.getByRole('heading', { name: 'Emergency hold active' })).toBeVisible()
  await page.reload()
  await expect(read('Active', active)).toContainText('Outcome unresolved')
  await expect(queued).toContainText('Emergency hold')
  const preview = (name: string) => page.getByRole('region', { name: 'Queue preview · ' + name })
  await expect(button('Resume dispatch · Installation')).toHaveCount(0)
  await button('Preview release · Installation').click()
  await expect(preview('Installation')).toContainText(pending)

  // Revoke from the exact run in Inbox while the first tab holds a reviewed preview.
  const inbox = await page.context().newPage()
  const grant = await read('Active', active).getByRole('link').getAttribute('href')
  await inbox.goto('/' + grant)
  await expect(inbox.getByText(/Emergency hold active/)).toBeVisible()
  await inbox.getByRole('button', { name: 'Revoke run grant' }).click()
  await expect(inbox.getByText('Revoked', { exact: true }).first()).toBeVisible()
  await inbox.close()
  await page.bringToFront()
  const isolated = read('Isolated', active)
  await expect(isolated).toContainText('No slot reserved · 0 available copies · No advancement · Outcome unresolved',
    { timeout: 12000 })
  // The controls revision is unchanged. The reviewed capacity is no longer valid.
  await button('Resume dispatch · Installation').click()
  await expect(page.getByRole('alert')).toContainText('Controls or work changed')
  await expect(button('Resume dispatch · Installation')).toHaveCount(0)
  await expect(queued).toContainText('Installation')
  await isolated.getByRole('button', { name: 'Return late result' }).click()
  await expect(isolated).toContainText('0 available copies · No advancement · Outcome recorded')

  for (const name of ['Installation', 'Storefront', 'Emergency hold']) {
    await button('Preview release · ' + name).click()
    await expect(preview(name)).toContainText(pending)
    await expect(preview(name)).toContainText('Still held by')
    await expect(preview(name)).toContainText('Analysis')
    await button(name === 'Emergency hold' ? 'Clear emergency hold' : 'Resume dispatch · ' + name).click()
    await expect(queued).not.toContainText(name)
    await expect(queued).toContainText('Analysis')
  }
  await button('Preview release · Analysis').click()
  await expect(preview('Analysis')).toContainText('Eligible after release')
  await button('Resume dispatch · Analysis').click()
  const resumed = read('Active', pending)
  await expect(resumed).toContainText('Slot reserved', { timeout: 12000 })
  await resumed.getByRole('button', { name: 'Return simulated result' }).click()
  await page.getByText(/^Completed · /).click()
  await expect(read('Completed', pending)).toContainText('Advanced')
  await expect(isolated).toContainText('No advancement')
  await button('Sign out').click()
  await expect(page.getByLabel('Sign-in code')).toBeVisible()
})
