import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';

const incident = {
  id: '92000000-0000-0000-0000-000000000001',
  eventTitle: 'Cairo River Cleanup',
  reporterUserName: 'chief.one',
  title: 'Equipment supply delay',
  description: 'Gloves and safety vests arrived 20 minutes after check-in.',
  occurredAt: '2026-10-22T09:15:00Z',
  reportedAt: '2026-10-22T10:00:00Z',
  reviewedAt: null,
  reviewNote: null,
};

const savedNote = 'Followed up with logistics supplier.';
const conflictMessage = 'This incident was already reviewed.';
const draftNote = 'Check the equipment delivery timeline.';

test('reconciles a concurrent incident review and shows the saved note', async ({ page }, testInfo) => {
  const requests = await mockReview(page, 'conflict');
  await openIncident(page);

  await page.getByLabel('Review note (optional)').fill(draftNote);
  await page.getByRole('button', { name: 'Mark reviewed' }).click();

  await expect(page.getByText(conflictMessage)).toBeVisible();
  await expect(page.getByText(savedNote)).toBeVisible();
  await expect(page.getByRole('heading', { name: incident.title })).toBeFocused();
  await expect(page.getByRole('button', { name: 'Mark reviewed' })).toHaveCount(0);
  expect(requests.pageLoads).toBe(2);
  expect(requests.notes).toEqual([draftNote]);

  if (testInfo.project.name === 'mobile-390') {
    const screenshot = testInfo.outputPath('concurrent-review-reconciled-390.png');
    await page.screenshot({ path: screenshot, fullPage: true });
    await testInfo.attach('Concurrent review on mobile', { path: screenshot, contentType: 'image/png' });
    const result = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'])
      .analyze();
    expect(result.violations).toEqual([]);
    await expectNoHorizontalOverflow(page);

    await page.locator('html').evaluate((element) => element.setAttribute('dir', 'rtl'));
    await expect(page.getByText(savedNote)).toBeVisible();
    await expectNoHorizontalOverflow(page);
    const rtlScreenshot = testInfo.outputPath('concurrent-review-reconciled-rtl-390.png');
    await page.screenshot({ path: rtlScreenshot, fullPage: true });
    await testInfo.attach('Concurrent review on mobile in RTL mode', {
      path: rtlScreenshot,
      contentType: 'image/png',
    });
  }
});

test('retries the list after a failed reconciliation without repeating the review', async ({ page }) => {
  const requests = await mockReview(page, 'conflict-refresh-failed');
  await openIncident(page);

  await page.getByLabel('Review note (optional)').fill(draftNote);
  await page.getByRole('button', { name: 'Mark reviewed' }).click();

  await expect(page.getByText(conflictMessage)).toBeVisible();
  await expect(page.getByText('Incidents could not be loaded.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Mark reviewed', disabled: false })).toHaveCount(0);
  expect(requests.notes).toEqual([draftNote]);

  const retry = page.getByRole('button', { name: 'Retry loading incidents' });
  await retry.focus();
  const failedRetry = page.waitForResponse(
    response => response.url().includes('/api/admin/incidents?page=1') && response.status() === 503,
  );
  await retry.press('Enter');
  await failedRetry;
  await expect(retry).toBeEnabled();
  await expect(retry).toBeFocused();
  await retry.press('Enter');

  await expect(page.getByText(savedNote)).toBeVisible();
  await expect(retry).toHaveCount(0);
  await expect(page.getByRole('heading', { name: 'Incident review' })).toBeFocused();
  expect(requests.pageLoads).toBe(4);
  expect(requests.notes).toEqual([draftNote]);
});

test('preserves an unsaved note after a failed review submission', async ({ page }) => {
  const requests = await mockReview(page, 'write-failed');
  await openIncident(page);

  const note = page.getByLabel('Review note (optional)');
  const submit = page.getByRole('button', { name: 'Mark reviewed' });
  await note.fill(draftNote);
  await submit.click();

  await expect(page.getByText('Review could not be saved.')).toBeVisible();
  await expect(note).toHaveValue(draftNote);
  await expect(submit).toBeEnabled();
  expect(requests.pageLoads).toBe(1);

  await submit.click();

  await expect(page.getByText('Incident marked reviewed.')).toBeVisible();
  await expect(page.getByText(draftNote)).toBeVisible();
  expect(requests.notes).toEqual([draftNote, draftNote]);
});

async function expectNoHorizontalOverflow(page: Page): Promise<void> {
  const hasOverflow = await page.locator('html').evaluate(
    (element) => element.scrollWidth > element.clientWidth,
  );
  expect(hasOverflow).toBe(false);
}

async function openIncident(page: Page): Promise<void> {
  await page.goto('/admin/incidents');
  await expect(page.getByRole('heading', { name: 'Incident review' })).toBeVisible();
  await expect(page.getByRole('heading', { name: incident.title })).toBeVisible();
}

async function mockReview(
  page: Page,
  scenario: 'conflict' | 'conflict-refresh-failed' | 'write-failed',
) {
  let pageLoads = 0;
  let reviewNote: string | null = null;
  const notes: string[] = [];

  await page.route('**/api/session/me', (route) =>
    route.fulfill({
      json: {
        userId: '10000000-0000-0000-0000-000000000001',
        userName: 'admin',
        roles: ['Admin'],
      },
    }),
  );
  await page.route('**/api/session/antiforgery', (route) =>
    route.fulfill({ json: { requestToken: 'test-xsrf-token' } }),
  );
  await page.route('**/api/notifications/unread-count', (route) =>
    route.fulfill({ json: { count: 0 } }),
  );
  await page.route('**/api/admin/incidents?page=1', (route) => {
    pageLoads += 1;
    if (scenario === 'conflict-refresh-failed' && (pageLoads === 2 || pageLoads === 3)) {
      return route.fulfill({ status: 503 });
    }
    return route.fulfill({
      json: {
        items: [
          { ...incident, reviewedAt: reviewNote ? '2026-10-22T12:30:00Z' : null, reviewNote },
        ],
        page: 1,
        pageSize: 50,
        hasMore: false,
      },
    });
  });
  await page.route(`**/api/admin/incidents/${incident.id}/review`, (route) => {
    const { note } = route.request().postDataJSON() as { note: string };
    notes.push(note);
    if (scenario === 'write-failed') {
      if (notes.length === 1) return route.fulfill({ status: 503 });
      reviewNote = note;
      return route.fulfill({
        json: { id: incident.id, reviewedAt: '2026-10-22T12:30:00Z', reviewNote },
      });
    }
    reviewNote = savedNote;
    return route.fulfill({
      status: 409,
      json: {
        code: 'incident_already_reviewed',
        status: 409,
        title: 'Incident has already been reviewed.',
        traceId: 'e2e',
      },
    });
  });

  return {
    notes,
    get pageLoads() {
      return pageLoads;
    },
  };
}
