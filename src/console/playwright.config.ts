import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: 'browser',
  timeout: 75000,
  use: { baseURL: 'http://127.0.0.1:5080' },
  workers: 1,
})
