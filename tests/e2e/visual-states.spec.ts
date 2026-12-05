import { expect, test } from '@playwright/test';

test.beforeEach(async ({ page }) => {
  await page.route('**/api/**', route => {
    const path = new URL(route.request().url()).pathname;
    if (path === '/api/session/me') {
      return route.fulfill({ json: { userId: 'admin-qa', userName: 'admin.qa', roles: ['Admin'] } });
    }
    if (path === '/api/notifications/unread-count') return route.fulfill({ json: { count: 0 } });
    if (path === '/api/events/drafts') return route.fulfill({ json: { items: [], page: 1, pageSize: 20 } });
    return route.fulfill({ json: [] });
  });
});

test('draft loading, network recovery and first-use empty state stay distinct', async ({ page }) => {
  let attempts = 0;
  let release!: () => void;
  const firstRequest = new Promise<void>(resolve => { release = resolve; });
  await page.route('**/api/events/drafts?*', async route => {
    if (++attempts === 1) {
      await firstRequest;
      return route.abort('failed');
    }
    return route.fulfill({ json: { items: [], page: 1, pageSize: 20 } });
  });
  await page.goto('/draft-events');
  try {
    await expect(page.getByRole('status').filter({ hasText: 'Loading Draft Events' })).toBeVisible();
    await expect(page.locator('app-loading-placeholder')).toHaveAttribute('aria-hidden', 'true');
    await expect(page.getByRole('heading', { name: 'No Draft Events yet' })).toHaveCount(0);
  } finally {
    release();
  }
  await expect(page.getByRole('alert')).toBeVisible();
  await expect(page.locator('app-loading-placeholder')).toHaveCount(0);
  await page.getByRole('button', { name: 'Retry' }).click();
  await expect(page.getByRole('heading', { name: 'Draft Events', exact: true })).toBeFocused();
  await expect(page.getByRole('heading', { name: 'No Draft Events yet' })).toBeVisible();
  await expect(page.locator('app-state-illustration')).toHaveAttribute('aria-hidden', 'true');
  await expect(page.getByRole('link', { name: 'Create Event' })).toBeVisible();
});

test('route feedback preserves focus and cancels motion when preference changes', async ({ page }) => {
  await page.addInitScript(() => {
    const animate = Element.prototype.animate;
    Element.prototype.animate = function (keyframes, options) {
      const animation = animate.call(this, keyframes, options);
      if (this.previousElementSibling?.localName === 'router-outlet') {
        animation.pause();
        this.setAttribute('data-test-route-motion', '');
        animation.addEventListener('cancel', () => {
          this.removeAttribute('data-test-route-motion');
          document.documentElement.setAttribute('data-test-route-cancelled', '');
        });
      }
      return animation;
    };
  });
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  await page.goto('/');
  const main = page.getByRole('main');
  await main.getByRole('link', { name: /Draft events/i }).click();
  await expect(main).toBeFocused();
  const moving = main.locator('[data-test-route-motion]');
  await expect(moving).toHaveCount(1);
  const frames = await moving.evaluate(view =>
    (view.getAnimations()[0].effect as KeyframeEffect).getKeyframes(),
  );
  expect(frames[0]).toHaveProperty('opacity');
  expect(frames[0]).not.toHaveProperty('transform');
  const quick = page.getByRole('navigation', { name: 'Quick navigation' });
  const navigation = await quick.isVisible() ? quick : page.getByRole('navigation', { name: 'Workspace navigation' });
  await navigation.getByRole('link', { name: /dashboard/i }).click();
  await expect(main.getByRole('heading', { name: 'Operational dashboard' })).toBeVisible();
  await expect(page.locator('html')).toHaveAttribute('data-test-route-cancelled', '');
  await expect(moving).toHaveCount(1);
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await expect(moving).toHaveCount(0);
  await page.goBack();
  await expect(main.getByRole('heading', { name: 'Draft Events', exact: true })).toBeVisible();
  await page.goBack();
  await expect(main.getByRole('heading', { name: 'Your workspace' })).toBeVisible();
  await expect(main).toBeFocused();
  await expect(moving).toHaveCount(0);
});
