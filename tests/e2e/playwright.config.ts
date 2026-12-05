import { defineConfig, devices } from '@playwright/test';

const isolatedPort = process.env.CARPEDIEM_E2E_ISOLATED_PORT;
const port = isolatedPort ?? '4200';
if (!/^\d{1,5}$/.test(port) || Number(port) < 1024 || Number(port) > 65535) {
  throw new Error('CARPEDIEM_E2E_ISOLATED_PORT must be a port from 1024 to 65535.');
}
const origin = `http://127.0.0.1:${port}`;

export default defineConfig({
  testDir: '.',
  fullyParallel: true,
  webServer: {
    command: `node node_modules/@angular/cli/bin/ng.js serve --host 127.0.0.1 --port ${port}${isolatedPort ? ' --proxy-config ../tests/e2e/isolated-proxy.json' : ''}`,
    cwd: '../../frontend',
    url: origin,
    reuseExistingServer: !isolatedPort,
    timeout: 120_000,
  },
  use: { baseURL: isolatedPort ? origin : 'http://localhost:4200', trace: 'retain-on-failure' },
  projects: [
    ...[320, 360, 390, 430].map(width => ({
      name: `mobile-${width}`,
      use: { ...devices['Desktop Chrome'], viewport: { width, height: 800 }, isMobile: true, hasTouch: true },
    })),
    { name: 'desktop', use: { ...devices['Desktop Chrome'], viewport: { width: 1280, height: 800 } } },
  ],
});
