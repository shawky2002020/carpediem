import { expect, test, type Page } from '@playwright/test';

const eventId = '70000000-0000-0000-0000-000000000001';
const reporterUserId = '40000000-0000-0000-0000-000000000001';
const incidentsPath = `/api/events/${eventId}/incidents`;
const report = {
  id: '92000000-0000-0000-0000-000000000001',
  eventId,
  reporterUserId,
  title: 'Equipment supply delay',
  description: 'Gloves arrived after check-in.',
  occurredAt: '2026-10-22T09:15:00Z',
  reportedAt: '2026-10-22T10:00:00Z',
  reviewedAt: null,
  reviewNote: null,
};

test('keeps a confirmed report visible when its list refresh fails', async ({ page }, testInfo) => {
  await mockLeaderSession(page);
  let reads = 0;
  let submissions = 0;
  await page.route(`**${incidentsPath}`, route => {
    if (route.request().method() === 'POST') {
      submissions += 1;
      return route.fulfill({ status: 201, json: report });
    }
    reads += 1;
    if (reads === 2) return route.fulfill({ status: 503 });
    return route.fulfill({ json: reads === 1 ? [] : [report] });
  });

  await page.goto(`/events/${eventId}/incidents`);
  const emptyState = page.getByText('No incidents are visible in your scope.');
  await expect(emptyState).toBeVisible();
  await page.getByLabel('Title').fill(` ${report.title} `);
  await page.getByLabel('Description').fill(report.description);
  const failedRefresh = page.waitForResponse(response =>
    response.url().endsWith(incidentsPath) && response.status() === 503,
  );
  await page.getByRole('button', { name: 'Submit incident' }).click();
  await failedRefresh;

  await expect(page.getByRole('status').filter({ hasText: 'Incident submitted for Admin review.' })).toBeVisible();
  await expect(page.getByText('Incidents could not be loaded.')).toBeVisible();
  await expect(emptyState).toHaveCount(0);
  const savedReport = page.getByRole('listitem').filter({ hasText: report.title });
  await expect(savedReport.getByRole('heading', { name: report.title, exact: true })).toBeVisible();
  await expect(savedReport.getByText('Awaiting Admin review')).toBeVisible();
  await expect(page.getByLabel('Title')).toBeEmpty();
  await expect(page.getByLabel('Description')).toBeEmpty();
  if (testInfo.project.name === 'mobile-390') {
    const screenshot = testInfo.outputPath('confirmed-report-failed-refresh-390.png');
    await savedReport.scrollIntoViewIfNeeded();
    await page.screenshot({ path: screenshot, fullPage: true });
    await testInfo.attach('Confirmed report after failed refresh', {
      path: screenshot,
      contentType: 'image/png',
    });
  }

  const retry = page.getByRole('button', { name: 'Retry loading incidents' });
  await retry.focus();
  await retry.press('Enter');
  await expect(page.getByRole('heading', { name: 'Reports 1' })).toBeFocused();
  await expect(retry).toHaveCount(0);
  await expect(savedReport).toHaveCount(1);
  expect(reads).toBe(3);
  expect(submissions).toBe(1);
});

test('distinguishes a failed initial read from an empty list and preserves an unsaved draft', async ({ page }) => {
  await mockLeaderSession(page);
  let reads = 0;
  await page.route(`**${incidentsPath}`, route => {
    if (route.request().method() === 'POST') return route.fulfill({ status: 503 });
    reads += 1;
    return reads === 1 ? route.fulfill({ status: 503 }) : route.fulfill({ json: [] });
  });

  await page.goto(`/events/${eventId}/incidents`);
  await expect(page.getByText('Incidents could not be loaded.')).toBeVisible();
  const emptyState = page.getByText('No incidents are visible in your scope.');
  await expect(emptyState).toHaveCount(0);
  await page.getByRole('button', { name: 'Retry loading incidents' }).click();
  await expect(emptyState).toBeVisible();
  const title = page.getByLabel('Title');
  const description = page.getByLabel('Description');
  await title.fill(report.title);
  await description.fill(report.description);
  await page.getByRole('button', { name: 'Submit incident' }).click();

  await expect(page.getByRole('alert')).toContainText('Incident could not be submitted.');
  await expect(title).toHaveValue(report.title);
  await expect(description).toHaveValue(report.description);
  await expect(emptyState).toBeVisible();
  expect(reads).toBe(2);
});

async function mockLeaderSession(page: Page): Promise<void> {
  await page.route('**/api/session/me', route => route.fulfill({
    json: { userId: reporterUserId, userName: 'leader.one', roles: ['Leader'] },
  }));
  await page.route('**/api/session/antiforgery', route => route.fulfill({ json: { requestToken: 'test-token' } }));
  await page.route('**/api/notifications/unread-count', route => route.fulfill({ json: { count: 0 } }));
}
