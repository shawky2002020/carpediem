import { createRequire } from 'node:module';
import { wireFixtures } from './visual-fixtures.mjs';

const require = createRequire(import.meta.url);
const { chromium, expect } = require('../../tests/e2e/node_modules/@playwright/test');
const baseURL = process.env.CARPEDIEM_BASE_URL ?? 'http://127.0.0.1:4216';
const browser = await chromium.launch();
const results = [];

try {
  for (const rate of [1, 4]) {
    const context = await browser.newContext({ viewport: { width: 390, height: 844 }, reducedMotion: 'no-preference' });
    try {
      const page = await context.newPage();
      await wireFixtures(page, 'Admin');
      await page.addInitScript(() => {
        const animate = Element.prototype.animate;
        window.routeMotionSamples = [];
        Element.prototype.animate = function (keyframes, options) {
          const animation = animate.call(this, keyframes, options);
          if (this.previousElementSibling?.localName === 'router-outlet') {
            window.routeMotionSamples.push({
              activeDuration: animation.effect.getComputedTiming().activeDuration,
              properties: Object.keys(keyframes[0]).sort(),
            });
          }
          return animation;
        };
      });
      const cdp = await context.newCDPSession(page);
      await cdp.send('Performance.enable');
      await cdp.send('Emulation.setCPUThrottlingRate', { rate });
      await page.goto(new URL('/visual-audit-missing-route', baseURL).href);
      await expect(page.getByRole('heading', { name: 'Your workspace' })).toBeVisible();
      await expect(page).toHaveURL(new URL('/', baseURL).href);
      const main = page.getByRole('main');
      const quick = page.getByRole('navigation', { name: 'Quick navigation' });
      const destinations = [
        ['Drafts', 'Draft Events'],
        ['Dashboard', 'Operational dashboard'],
        [/Notifications/, 'Notifications'],
      ];
      const navigate = async () => {
        for (const [name, heading] of destinations) {
          await quick.getByRole('link', { name }).click();
          await expect(main.getByRole('heading', { name: heading, exact: true })).toBeVisible();
          await expect(main).toBeFocused();
        }
      };
      const measure = async () => Object.fromEntries((await cdp.send('Performance.getMetrics')).metrics
        .map(({ name, value }) => [name, value]));
      const settleRoutes = async () => {
        await page.waitForFunction(() => window.routeMotionSamples.length === 3);
        await page.waitForFunction(() => !document.querySelector('router-outlet + *').getAnimations().length);
      };

      await navigate();
      await settleRoutes();
      await page.evaluate(() => document.fonts.ready);
      const before = await measure();
      await page.evaluate(() => { window.routeMotionSamples.length = 0; });
      await navigate();
      await settleRoutes();
      const after = await measure();
      const delta = name => Number((after[name] - before[name]).toFixed(4));
      results.push({
        cpuThrottle: rate,
        layoutCount: delta('LayoutCount'),
        layoutDurationSeconds: delta('LayoutDuration'),
        taskDurationSeconds: delta('TaskDuration'),
        animations: await page.evaluate(() => window.routeMotionSamples),
      });
    } finally {
      await context.close();
    }
  }
} finally {
  await browser.close();
}

console.log(JSON.stringify({ baseURL, chromium: browser.version(), viewport: [390, 844], results }, null, 2));
