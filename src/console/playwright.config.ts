import { defineConfig } from '@playwright/test'

const hybrid = process.env.TEST_PROFILE === 'hybrid'
const baseURL = hybrid ? 'http://127.0.0.1:5173' : 'http://127.0.0.1:5080'

export default defineConfig({
  testDir: 'browser',
  timeout: 75000,
  use: { baseURL },
  webServer: hybrid ? { command: 'node node_modules/vite/bin/vite.js', url: baseURL } : undefined,
})
