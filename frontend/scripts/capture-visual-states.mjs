import { createRequire } from 'node:module';
import { mkdir, mkdtemp, readdir, rename, rmdir, unlink } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { resolve } from 'node:path';
import { wireFixtures } from './visual-fixtures.mjs';

const require = createRequire(import.meta.url);
const { chromium, expect } = require('../../tests/e2e/node_modules/@playwright/test');
const { AxeBuilder } = require('../../tests/e2e/node_modules/@axe-core/playwright');
const phase = process.argv[2];
if (!['before', 'refinement', 'after'].includes(phase)) throw new Error('Specify before, refinement or after.');

const baseUrl = process.env.CARPEDIEM_BASE_URL ?? 'http://127.0.0.1:4216';
const root = resolve(process.env.CARPEDIEM_CRAFT_DIR ?? 'artifacts/craft');
const output = resolve(root, phase);
await mkdir(output, { recursive: true });

async function capture(page, name, width) {
  await page.evaluate(() => document.fonts.ready);
  await page.screenshot({ path: resolve(output, `${name}-${width}.png`), animations: 'disabled' });
  if (phase === 'after') {
    const { violations } = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa']).analyze();
    expect(violations, `${name} at ${width}px`).toEqual([]);
  }
}

const browser = await chromium.launch();
const recordings = resolve(root, 'recordings');
const draftVideoDirectory = phase === 'after' ? await mkdtemp(resolve(tmpdir(), 'carpediem-visual-')) : undefined;
try {
  if (draftVideoDirectory) await mkdir(recordings, { recursive: true });
  for (const width of [390, 768, 1440]) {
    const context = await browser.newContext({
      viewport: { width, height: width === 390 ? 844 : 960 },
      ...(draftVideoDirectory && width === 390
        ? { recordVideo: { dir: draftVideoDirectory, size: { width, height: 844 } } }
        : {}),
    });
    try {
      const page = await context.newPage();
      await wireFixtures(page, 'Admin');
      let release;
      const response = new Promise(resolveResponse => { release = resolveResponse; });
      let attempts = 0;
      await page.route('**/api/events/drafts?*', async route => {
        if (++attempts === 1) {
          await response;
          return route.abort('failed');
        }
        return route.fulfill({ json: { items: [], page: 1, pageSize: 20 } });
      });

      await page.goto(baseUrl + '/draft-events');
      try {
        await expect(page.getByRole('status').filter({ hasText: 'Loading Draft Events' })).toBeVisible();
        await capture(page, 'drafts-loading', width);
        if (page.video()) await page.waitForTimeout(650);
      } finally {
        release();
      }
      await expect(page.getByRole('alert')).toBeVisible();
      await capture(page, 'drafts-network-error', width);
      if (page.video()) await page.waitForTimeout(650);
      await page.getByRole('button', { name: 'Retry' }).click();
      await expect(page.getByRole('heading', { name: 'No Draft Events yet' })).toBeVisible();
      await capture(page, 'drafts-empty', width);
      const video = page.video();
      if (video) {
        await page.waitForTimeout(650);
        await page.close();
        await video.saveAs(resolve(recordings, 'draft-loading-and-retry.webm'));
      }
    } finally {
      await context.close();
    }

    for (const [role, path, api, name, value, heading] of [
      ['ChiefLeader', '/my-appointments', '**/api/chief-leader/appointments', 'appointments-empty', [], 'No pending appointments'],
      ['Leader', '/notifications', '**/api/notifications', 'notifications-empty', [], 'You have no notifications yet.'],
    ]) {
      const emptyContext = await browser.newContext({ viewport: { width, height: width === 390 ? 844 : 960 } });
      try {
        const page = await emptyContext.newPage();
        await wireFixtures(page, role);
        await page.route(api, route => route.fulfill({ json: value }));
        await page.route('**/api/notifications/unread-count', route => route.fulfill({ json: { count: 0 } }));
        await page.goto(baseUrl + path, { waitUntil: 'networkidle' });
        await expect(page.getByText(heading, { exact: true })).toBeVisible();
        await capture(page, name, width);
      } finally {
        await emptyContext.close();
      }
    }
  }
  if (phase === 'after') {
    const viewport = { width: 390, height: 560 };
    const context = await browser.newContext({
      viewport, hasTouch: true, isMobile: true,
      recordVideo: { dir: recordings, size: viewport },
    });
    try {
      const page = await context.newPage();
      await wireFixtures(page, 'Admin');
      const cdp = await context.newCDPSession(page);
      await cdp.send('Emulation.setCPUThrottlingRate', { rate: 4 });
      await context.tracing.start({ screenshots: true, snapshots: true });
      await page.goto(baseUrl);
      const menu = page.getByRole('button', { name: 'Menu', exact: true });
      await menu.focus();
      await page.keyboard.press('Enter');
      await expect(page.getByRole('navigation', { name: 'Workspace navigation' })).toBeVisible();
      await page.waitForTimeout(350);
      await page.keyboard.press('Escape');
      await expect(menu).toBeFocused();

      const quick = page.getByRole('navigation', { name: 'Quick navigation' });
      await quick.getByRole('link', { name: 'Drafts', exact: true }).tap();
      await quick.getByRole('link', { name: 'Dashboard', exact: true }).tap();
      await quick.getByRole('link', { name: /notifications/i }).tap();
      await expect(page.getByRole('heading', { name: 'Notifications', exact: true })).toBeVisible();
      await expect(page.getByRole('main')).toBeFocused();
      await page.goBack();
      await expect(page.getByRole('heading', { name: 'Operational dashboard' })).toBeVisible();
      await page.waitForTimeout(500);
      await context.tracing.stop({ path: resolve(recordings, 'rapid-navigation-trace.zip') });
      const video = page.video();
      await page.close();
      await rename(await video.path(), resolve(recordings, 'rapid-navigation.webm'));
    } finally {
      await context.close();
    }
  }
} finally {
  await browser.close();
  if (draftVideoDirectory) {
    for (const file of await readdir(draftVideoDirectory)) await unlink(resolve(draftVideoDirectory, file));
    await rmdir(draftVideoDirectory);
  }
}
console.log(`Captured 15 ${phase} interface states across three viewport widths.`);
