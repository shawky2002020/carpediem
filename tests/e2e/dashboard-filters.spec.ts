import { expect, test } from '@playwright/test';

test('event filters keep their place while loading and recover from an empty view', async ({ page }) => {
  let release!: () => void;
  const response = new Promise<void>(resolve => { release = resolve; });
  await page.route('**/api/**', async route => {
    switch (new URL(route.request().url()).pathname) {
      case '/api/session/me':
        return route.fulfill({ json: { userId: 'admin-qa', userName: 'admin.qa', roles: ['Admin'] } });
      case '/api/notifications/unread-count':
        return route.fulfill({ json: { count: 0 } });
      case '/api/dashboard/events':
        await response;
        return route.fulfill({ json: [{
          eventId: 'event-qa', title: 'Camp orientation', location: 'Campsite', status: 'Published',
          startDateTime: '2026-12-12T08:00:00Z', endDateTime: '2026-12-12T16:00:00Z',
          inProgress: false, pendingAttendance: true, activeRosterCount: 2, availableUnassignedCount: 6,
        }] });
      default: return route.fulfill({ json: [] });
    }
  });
  await page.goto('/dashboard');
  const filters = page.getByRole('group', { name: 'Filter events by status' });
  const status = page.getByRole('status').filter({ hasText: /Loading events|showing/ });
  try {
    await expect(status).toHaveText('Loading events…');
    await expect(filters.getByRole('button', { name: 'Closed' })).toBeDisabled();
  } finally {
    release();
  }
  const closed = filters.getByRole('button', { name: 'Closed 0' });
  await closed.focus();
  await page.keyboard.press('Enter');
  await expect(closed).toBeFocused();
  await expect(closed).toHaveAttribute('aria-pressed', 'true');
  await expect(status).toHaveText('Closed · showing 0 of 1 event');
  await expect(page.getByRole('heading', { name: 'No events in this view' })).toBeVisible();
  await page.getByRole('button', { name: 'Show all events' }).click();
  await expect(filters.getByRole('button', { name: 'All 1' })).toBeFocused();
  await expect(page.getByRole('heading', { name: 'Camp orientation' })).toBeVisible();
});

test('account filters reset the sheet before applying and clear the active count', async ({ page }) => {
  await page.route('**/api/**', route => {
    switch (new URL(route.request().url()).pathname) {
      case '/api/session/me':
        return route.fulfill({ json: { userId: 'admin-qa', userName: 'admin.qa', roles: ['Admin'] } });
      case '/api/notifications/unread-count':
        return route.fulfill({ json: { count: 0 } });
      case '/api/admin/accounts':
        return route.fulfill({ json: {
          items: [], page: 1, pageSize: 20, totalAccounts: 1, matchingAccounts: 0, reviewCount: 0, hasMore: false,
        } });
      default: return route.fulfill({ json: [] });
    }
  });
  await page.goto('/admin/accounts');
  const filters = page.getByRole('button', { name: /^Filters/ });
  await filters.click();
  const dialog = page.getByRole('dialog', { name: 'Filters' });
  const role = dialog.getByRole('checkbox', { name: 'Chief Leader' });
  await role.check();
  await dialog.getByRole('radio', { name: 'Inactive' }).check();
  await dialog.getByRole('button', { name: 'Reset choices' }).click();
  await expect(role).not.toBeChecked();
  await expect(dialog.getByRole('radio', { name: 'Any status' })).toBeChecked();
  await role.check();
  await dialog.getByRole('button', { name: 'Apply filters' }).click();
  const applied = page.getByRole('group', { name: 'Applied filters' });
  await expect(applied.getByRole('button', { name: 'Remove Chief Leader filter' })).toBeVisible();
  await applied.getByRole('button', { name: 'Clear filters' }).click();
  await expect(applied).toHaveCount(0);
  await expect(filters).toBeFocused();
});
