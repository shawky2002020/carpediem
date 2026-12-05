import { expect, test } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { mockDraftApi } from './draft-api.fixture';

const correlationId = '95000000-0000-0000-0000-000000000015';
const proposal = {
  correlationId,
  proposal: {
    status: 'needs_review',
    title: 'Blue Lantern',
    location: null,
    start: { localDateTime: '2026-12-04T14:00', offset: '+02:00' },
    end: { localDateTime: '2026-12-04T16:00', offset: '+02:00' },
    resolvedDate: '2026-12-04',
    notes: null,
    clarifications: [{ field: 'location', code: 'required', message: 'Enter the confirmed location.' }],
    allowedOffsets: {},
  },
};

test('Admin reviews Cairo times, completes missing fields and explicitly creates the draft', async ({ page }, testInfo) => {
  const api = await mockDraftApi(page);
  await page.route('**/api/events/draft-copilot/availability', route => route.fulfill({ json: { enabled: true } }));
  await page.route('**/api/events/draft-copilot/proposal', route => route.fulfill({ json: proposal }));
  await page.goto('/draft-events/new');
  await page.getByText('Draft with AI', { exact: true }).press('Enter');
  await page.getByLabel('Describe the event').fill('Draft Blue Lantern next Friday from 14:00 to 16:00.');
  await page.getByRole('button', { name: 'Suggest draft details' }).click();
  await expect(page.getByRole('region', { name: 'Suggested details' })).toContainText('2026-12-04T14:00 +02:00');
  await expect(page.getByText('Enter the confirmed location.')).toBeVisible();
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
  expect(overflow).toBe(false);
  const { violations } = await new AxeBuilder({ page }).include('.draft-assist').analyze();
  expect(violations).toEqual([]);
  await page.screenshot({ path: testInfo.outputPath('proposal.png'), fullPage: true });
  expect(api.createCount).toBe(0);

  await page.getByRole('button', { name: 'Use suggestions in form' }).click();
  await expect(page.getByLabel('Title *')).toHaveValue('Blue Lantern');
  await expect(page.getByLabel('Start date and time *')).toHaveValue('2026-12-04T14:00');
  await page.getByRole('button', { name: 'Create Draft' }).click();
  await expect(page.getByText('Location is required.')).toBeVisible();
  expect(api.createCount).toBe(0);
  await page.getByLabel('Location *').fill('Cedar Hall');
  await page.getByLabel('Title *').fill('Blue Lantern Workshop');
  const submitted = page.waitForRequest(request =>
    new URL(request.url()).pathname === '/api/events/drafts' && request.method() === 'POST');
  await page.getByRole('button', { name: 'Create Draft' }).click();
  const request = await submitted;
  expect(request.headers()['x-draft-proposal']).toBe(correlationId);
  expect(request.headers()['x-correlation-id']).toBe(correlationId);
  expect(request.headers()['idempotency-key']).toBeTruthy();
  expect(request.postDataJSON().title).toBe('Blue Lantern Workshop');
  await expect(page.getByText('Draft Event created.')).toBeVisible();
  expect(api.createCount).toBe(1);
});

test('provider failure leaves entered form values and offers a retry', async ({ page }) => {
  await mockDraftApi(page);
  await page.route('**/api/events/draft-copilot/availability', route => route.fulfill({ json: { enabled: true } }));
  let attempts = 0;
  await page.route('**/api/events/draft-copilot/proposal', route => {
    attempts++;
    return attempts === 1
      ? route.fulfill({ status: 503, json: { title: 'Draft assistance is unavailable.', code: 'provider_unavailable' } })
      : route.fulfill({ json: proposal });
  });
  await page.goto('/draft-events/new');
  await page.getByLabel('Title *').fill('Manual entry');
  await page.getByText('Draft with AI', { exact: true }).click();
  await page.getByRole('button', { name: 'Use an example' }).click();
  await page.getByRole('button', { name: 'Suggest draft details' }).click();
  await expect(page.getByRole('alert').filter({ hasText: 'Draft assistance is unavailable.' })).toBeVisible();
  await expect(page.getByLabel('Title *')).toHaveValue('Manual entry');
  await page.getByRole('button', { name: 'Retry suggestion' }).click();
  await expect(page.getByRole('region', { name: 'Suggested details' })).toBeVisible();
  await expect(page.getByLabel('Title *')).toHaveValue('Manual entry');
});

test('Flagged-off assistance stays hidden while Admin can save a manual draft', async ({ page }) => {
  const api = await mockDraftApi(page);
  await page.route('**/api/events/draft-copilot/availability', route => route.fulfill({ json: { enabled: false } }));
  let proposals = 0;
  await page.route('**/api/events/draft-copilot/proposal', route => {
    proposals++;
    return route.fulfill({ status: 404 });
  });
  const availability = page.waitForResponse(response => response.url().endsWith('/draft-copilot/availability'));
  await page.goto('/draft-events/new');
  expect((await availability).ok()).toBe(true);
  await expect(page.getByText('Draft with AI', { exact: true })).toHaveCount(0);
  await page.getByLabel('Title *').fill('Manual draft');
  await page.getByLabel('Location *').fill('Cedar Hall');
  await page.getByLabel('Start date and time *').fill('2026-12-05T14:00');
  await page.getByLabel('End date and time *').fill('2026-12-05T16:00');
  await page.getByRole('button', { name: 'Create Draft' }).click();
  await expect(page.getByText('Draft Event created.')).toBeVisible();
  expect(api.createCount).toBe(1);
  expect(proposals).toBe(0);
});
