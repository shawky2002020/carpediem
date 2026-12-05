import { createRequire } from 'node:module';
import { mkdir, rename } from 'node:fs/promises';
import { resolve } from 'node:path';
import { eventId, wireFixtures } from './visual-fixtures.mjs';

const require = createRequire(import.meta.url);
const { chromium, expect } = require('../../tests/e2e/node_modules/@playwright/test');
const directory = resolve(process.env.CARPEDIEM_WALKTHROUGH_DIR ?? 'artifacts/app-walkthrough');
await mkdir(directory, { recursive: true });
const browser = await chromium.launch();
try {
  const viewport = { width: 390, height: 844 };
  const context = await browser.newContext({
    baseURL: process.env.CARPEDIEM_BASE_URL ?? 'http://127.0.0.1:4216',
    viewport, isMobile: true, hasTouch: true,
    recordVideo: { dir: directory, size: viewport },
  });
  const page = await context.newPage();
  await wireFixtures(page, 'Admin');
  let releaseFirst;
  let releaseSecond;
  const firstLoad = new Promise(resolveLoad => { releaseFirst = resolveLoad; });
  const secondLoad = new Promise(resolveLoad => { releaseSecond = resolveLoad; });
  let loads = 0;
  await page.route('**/api/dashboard/events', async route => {
    if (++loads === 1) {
      await firstLoad;
      return route.fulfill({ json: [] });
    }
    await secondLoad;
    return route.fulfill({ json: [{
      eventId, title: 'Winter camp orientation', location: 'Mango Tree Campsite', status: 'Published',
      startDateTime: '2026-12-12T07:00:00Z', endDateTime: '2026-12-12T13:00:00Z',
      inProgress: false, pendingAttendance: false, activeRosterCount: 3, availableUnassignedCount: 2,
    }] });
  });
  try {
    await page.goto('/dashboard');
    await page.getByRole('status').filter({ hasText: 'Loading events…' }).waitFor();
    await page.evaluate(() => document.fonts.ready);
    await page.waitForTimeout(950);
    releaseFirst();
    await expect(page.getByRole('heading', { name: 'No events to show' })).toBeVisible();
    await page.waitForTimeout(950);
    await page.getByRole('button', { name: 'Refresh', exact: true }).tap();
    await expect(page.getByRole('button', { name: 'Refreshing…' })).toBeDisabled();
    await page.waitForTimeout(650);
    releaseSecond();
    await expect(page.getByRole('heading', { name: 'Winter camp orientation' })).toBeVisible();
    await page.waitForTimeout(1000);
    await page.getByRole('button', { name: 'Closed 0' }).tap();
    await expect(page.getByRole('heading', { name: 'No events in this view' })).toBeVisible();
    await page.waitForTimeout(900);
    await page.getByRole('button', { name: 'Show all events' }).tap();
    await expect(page.getByRole('heading', { name: 'Winter camp orientation' })).toBeVisible();
    await page.waitForTimeout(700);
  } finally {
    releaseFirst();
    releaseSecond();
    await context.close();
  }
  await rename(await page.video().path(), resolve(directory, 'dashboard-states.webm'));
} finally {
  await browser.close();
}
