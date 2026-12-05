import { expect, test } from '@playwright/test';

test('public actions pair visible icons with distinct button and link styles', async ({ page }) => {
  await page.route('**/api/session/me', route => route.fulfill({ status: 401, json: {} }));
  await page.goto('/');
  const welcome = page.getByRole('main');
  const signIn = welcome.getByRole('link', { name: 'Sign in', exact: true });
  const register = welcome.getByRole('link', { name: 'Register as a Leader', exact: true });

  await expect(signIn.locator('app-icon')).toBeVisible();
  await expect(register.locator('app-icon')).toBeVisible();
  await expect(signIn).toHaveClass(/cd-btn--primary/);
  await expect(register).toHaveClass(/cd-btn--secondary/);
  await page.evaluate(() => { document.documentElement.style.fontSize = '200%'; });
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBeLessThanOrEqual(1);
  await page.evaluate(() => { document.documentElement.style.removeProperty('font-size'); });
  await signIn.focus();
  await page.keyboard.press('Enter');
  await expect(welcome.getByRole('heading', { name: 'Sign in' })).toBeVisible();
  const inlineRegistration = welcome.getByRole('link', { name: 'Register as a Leader' });
  await expect(inlineRegistration).toHaveCSS('text-decoration-line', 'underline');
  await expect(inlineRegistration.locator('app-icon')).toHaveAttribute('aria-hidden', 'true');

  const passwordToggle = welcome.getByRole('button', { name: 'Show password' });
  const transform = () => passwordToggle.evaluate(control => getComputedStyle(control).transform);
  const restingTransform = await transform();
  const bounds = (await passwordToggle.boundingBox())!;
  await page.mouse.move(bounds.x + bounds.width / 2, bounds.y + bounds.height / 2);
  await page.mouse.down();
  try {
    expect(await transform()).toBe(restingTransform);
  } finally {
    await page.mouse.up();
  }
});

test('action feedback animates with motion enabled and respects reduced motion', async ({ page }) => {
  await page.route('**/api/session/me', route => route.fulfill({ status: 401, json: {} }));
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  await page.goto('/design-lab');
  const action = page.getByRole('button', { name: 'Toggle loading' });
  await expect(action.locator('app-icon')).toBeVisible();
  expect(await action.evaluate(e => getComputedStyle(e).transitionDuration.split(',').some(t => parseFloat(t) > 0))).toBe(true);
  await action.click();
  const placeholder = page.locator('app-loading-placeholder');
  await expect(placeholder).toBeVisible();
  expect(await placeholder.locator('.marker').first().evaluate(e => getComputedStyle(e).animationName)).not.toBe('none');

  await page.emulateMedia({ reducedMotion: 'reduce' });
  expect(await action.evaluate(e => getComputedStyle(e).transitionDuration.split(',').every(t => parseFloat(t) === 0))).toBe(true);
  expect(await placeholder.locator('.marker').first().evaluate(e => getComputedStyle(e).animationName)).toBe('none');
  await action.focus();
  await page.keyboard.press('Space');
  await expect(action).toHaveAttribute('aria-pressed', 'false');
  await expect(placeholder).toHaveCount(0);
});
