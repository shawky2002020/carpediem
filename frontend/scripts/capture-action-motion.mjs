import { createRequire } from 'node:module';
import { mkdir, rename } from 'node:fs/promises';
import { resolve } from 'node:path';
import { wireFixtures } from './visual-fixtures.mjs';

const require = createRequire(import.meta.url);
const { chromium, expect } = require('../../tests/e2e/node_modules/@playwright/test');
const baseURL = process.env.CARPEDIEM_BASE_URL ?? 'http://127.0.0.1:4216';
const directory = resolve(process.env.CARPEDIEM_ACTION_CAPTURE_DIR ?? 'artifacts/action-motion');
await mkdir(directory, { recursive: true });
const browser = await chromium.launch();

try {
  for (const width of [390, 1440]) {
    const page = await browser.newPage({ baseURL, viewport: { width, height: width === 390 ? 1040 : 900 } });
    try {
      await wireFixtures(page, 'Admin');
      await page.goto('/design-lab');
      await expect(page.getByRole('heading', { name: 'Primary button' })).toBeVisible();
      await page.evaluate(() => document.fonts.ready);
      await page.locator('#actions').screenshot({ path: resolve(directory, `action-showcase-${width}.png`) });
    } finally {
      await page.close();
    }
  }
  const viewport = { width: 390, height: 844 };
  const context = await browser.newContext({ baseURL, viewport, hasTouch: true, isMobile: true,
    recordVideo: { dir: directory, size: viewport } });
  const page = await context.newPage();
  try {
    await wireFixtures(page, 'Admin');
    await page.goto('/dashboard');
    await expect(page.getByRole('heading', { name: 'Operational dashboard' })).toBeVisible();
    await page.evaluate(() => document.fonts.ready);
    const moreActions = page.locator('.event-details').first();
    await moreActions.locator('summary').tap();
    await expect(moreActions).toHaveAttribute('open', '');
    await page.waitForTimeout(500);
    await moreActions.locator('summary').tap();
    await expect(moreActions).not.toHaveAttribute('open', '');
    await page.waitForTimeout(400);
    await page.getByRole('link', { name: 'Create draft event' }).tap();
    await expect(page.getByRole('heading', { name: 'Create Draft Event' })).toBeVisible();
    await page.getByRole('button', { name: 'Create Draft' }).tap();
    await expect(page.getByText('Review the highlighted fields', { exact: false })).toBeVisible();
    await page.waitForTimeout(600);
    await page.goto('/design-lab');
    await page.getByRole('button', { name: 'Toggle loading' }).tap();
    await expect(page.getByRole('status').filter({ hasText: 'Loading events…' })).toBeVisible();
    await page.waitForTimeout(1000);
    await page.getByRole('button', { name: 'Confirm selection' }).tap();
    await expect(page.getByRole('dialog', { name: 'Confirm this selection?' })).toBeVisible();
    await page.waitForTimeout(600);
    await page.getByRole('button', { name: 'Confirm', exact: true }).tap();
    await expect(page.getByText('Selection confirmed.')).toBeVisible();
    await page.waitForTimeout(500);
  } finally {
    const video = page.video();
    await context.close();
    if (video) await rename(await video.path(), resolve(directory, 'interaction-preview.webm'));
  }
} finally {
  await browser.close();
}
