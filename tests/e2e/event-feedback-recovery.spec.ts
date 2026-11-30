import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';

const eventId = '70000000-0000-0000-0000-000000000001';
const leaderId = '40000000-0000-0000-0000-000000000001';
const secondLeaderId = '40000000-0000-0000-0000-000000000002';
const feedbackId = '91000000-0000-0000-0000-000000000001';
const eventTitle = 'Cairo River Cleanup';
const feedbackPath = `/api/events/${eventId}/feedback`;
const contextPath = `${feedbackPath}/context`;

test('renders the saved event rating without requesting new context', async ({ page }) => {
  const saved = {
    id: feedbackId,
    kind: 'Event',
    leaderUserId: null,
    rating: 4,
    comment: 'Well organized.',
  } satisfies SavedRating;
  const api = await mockFeedback(page, 'Leader', {
    context: (reads) => reads === 1
      ? { status: 200, body: context('Leader') }
      : { status: 503, body: { code: 'unavailable', title: 'Feedback could not be loaded.' } },
    submit: () => ({ status: 201, body: saved }),
  });
  await page.goto(`/events/${eventId}/feedback`);

  const form = ratingForm(page, 'Rate this Event');
  await form.getByRole('radio', { name: '4 of 5' }).check();
  await form.getByLabel('Comment (optional)').fill(`  ${saved.comment}  `);
  await form.getByRole('button', { name: 'Submit rating' }).click();

  await expect(page.getByRole('status').filter({ hasText: 'Rating submitted.' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Your submitted ratings' })).toBeFocused();
  await expect(page.getByText(saved.comment)).toHaveJSProperty('textContent', saved.comment);
  await expect(page.getByText('★ 4 of 5')).toBeVisible();
  await expect(form).toHaveCount(0);
  expect(api.reads).toBe(1);
  expect(api.writes).toEqual([{
    path: `${feedbackPath}/event`,
    body: { rating: 4, comment: `  ${saved.comment}  ` },
  }]);
});

test('reconciles a duplicate leader rating with a read-only retry', async ({ page }, testInfo) => {
  const saved = {
    id: feedbackId,
    kind: 'Leader',
    leaderUserId: leaderId,
    rating: 4,
    comment: 'Coordinated volunteer check-in.',
  } satisfies SavedRating;
  const api = await mockFeedback(page, 'ChiefLeader', {
    context: (reads) => reads === 2
      ? { status: 503, body: { code: 'unavailable', title: 'Feedback could not be loaded.' } }
      : { status: 200, body: context('ChiefLeader', reads > 2 ? [saved] : []) },
    submit: () => ({
      status: 409,
      body: {
        code: 'feedback_already_submitted',
        status: 409,
        title: 'You have already submitted this rating.',
      },
    }),
  });
  await page.goto(`/events/${eventId}/feedback`);

  const firstForm = ratingForm(page, 'Rate leader.one');
  const secondForm = ratingForm(page, 'Rate leader.two');
  await firstForm.getByRole('radio', { name: '5 of 5' }).check();
  await firstForm.getByLabel('Comment (optional)').fill('Draft from this tab.');
  await secondForm.getByRole('radio', { name: '3 of 5' }).check();
  await secondForm.getByLabel('Comment (optional)').fill('Draft for another Leader.');
  await firstForm.getByRole('button', { name: 'Submit rating' }).click();

  await expect(page.getByText('This rating was already submitted.')).toBeVisible();
  await expect(page.getByText('Feedback could not be loaded.')).toBeVisible();
  await expect(firstForm.getByRole('button', { name: 'Submit rating', disabled: false })).toHaveCount(0);
  await expect(secondForm.getByRole('button', { name: 'Submit rating' })).toBeEnabled();
  expect(api.reads).toBe(2);
  expect(api.writes).toEqual([{
    path: `${feedbackPath}/leaders/${leaderId}`,
    body: { rating: 5, comment: 'Draft from this tab.' },
  }]);

  await page.getByRole('button', { name: 'Retry loading feedback' }).click();
  await expect(page.getByRole('heading', { name: 'Your submitted ratings' })).toBeFocused();
  await expect(page.getByText(saved.comment)).toBeVisible();
  await expect(page.getByText('★ 4 of 5')).toBeVisible();
  await expect(firstForm).toHaveCount(0);
  await expect(secondForm.getByRole('radio', { name: '3 of 5' })).toBeChecked();
  await expect(secondForm.getByLabel('Comment (optional)')).toHaveValue('Draft for another Leader.');
  expect(api.reads).toBe(3);
  expect(api.writes).toHaveLength(1);

  if (testInfo.project.name === 'mobile-390') {
    const screenshot = testInfo.outputPath('duplicate-rating-reconciled-390.png');
    await page.screenshot({ path: screenshot, fullPage: true });
    await testInfo.attach('Reconciled rating on mobile', { path: screenshot, contentType: 'image/png' });
    const result = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa'])
      .analyze();
    expect(result.violations).toEqual([]);
    await expectNoHorizontalOverflow(page);

    await page.locator('html').evaluate((element) => element.setAttribute('dir', 'rtl'));
    await expectNoHorizontalOverflow(page);
    const rtlScreenshot = testInfo.outputPath('duplicate-rating-reconciled-rtl-390.png');
    await page.screenshot({ path: rtlScreenshot, fullPage: true });
    await testInfo.attach('Reconciled rating in RTL', { path: rtlScreenshot, contentType: 'image/png' });
  }
});

test('preserves the selected rating and comment after an ordinary submission failure', async ({ page }) => {
  const draft = 'The check-in process was clear.';
  const api = await mockFeedback(page, 'Leader', {
    submit: (writes) => writes === 1
      ? { status: 503, body: { code: 'unavailable', title: 'Rating could not be submitted.' } }
      : {
        status: 201,
        body: { id: feedbackId, kind: 'Event', leaderUserId: null, rating: 3, comment: draft },
      },
  });
  await page.goto(`/events/${eventId}/feedback`);

  const form = ratingForm(page, 'Rate this Event');
  const rating = form.getByRole('radio', { name: '3 of 5' });
  const comment = form.getByLabel('Comment (optional)');
  const submit = form.getByRole('button', { name: 'Submit rating' });
  await rating.check();
  await comment.fill(draft);
  await submit.click();

  await expect(page.getByText('Rating could not be submitted.')).toBeVisible();
  await expect(rating).toBeChecked();
  await expect(comment).toHaveValue(draft);
  await expect(submit).toBeEnabled();
  expect(api.reads).toBe(1);
  expect(api.writes).toHaveLength(1);

  await submit.click();
  await expect(page.getByText(draft)).toBeVisible();
  expect(api.reads).toBe(1);
  expect(api.writes).toEqual([
    { path: `${feedbackPath}/event`, body: { rating: 3, comment: draft } },
    { path: `${feedbackPath}/event`, body: { rating: 3, comment: draft } },
  ]);
});

type Role = 'Leader' | 'ChiefLeader';
type MockResponse = { status: number; body: object };
type SavedRating = {
  id: string;
  kind: 'Leader' | 'Event';
  leaderUserId: string | null;
  rating: number;
  comment: string | null;
};

function context(role: Role, ownFeedback: SavedRating[] = []) {
  return {
    eventId,
    eventTitle,
    canRateEvent: role === 'Leader',
    canRateLeaders: role === 'ChiefLeader',
    leaders: role === 'ChiefLeader'
      ? [{ userId: leaderId, userName: 'leader.one' }, { userId: secondLeaderId, userName: 'leader.two' }]
      : [],
    ownFeedback,
  };
}

function ratingForm(page: Page, heading: string) {
  return page.locator('form').filter({ has: page.getByRole('heading', { name: heading, exact: true }) });
}

async function expectNoHorizontalOverflow(page: Page): Promise<void> {
  const hasOverflow = await page.locator('html').evaluate(
    (element) => element.scrollWidth > element.clientWidth,
  );
  expect(hasOverflow).toBe(false);
}

async function mockFeedback(
  page: Page,
  role: Role,
  options: { context?: (reads: number) => MockResponse; submit: (writes: number) => MockResponse },
) {
  let reads = 0;
  const writes: { path: string; body: unknown }[] = [];
  await page.route('**/api/session/me', (route) =>
    route.fulfill({
      json: {
        userId: '10000000-0000-0000-0000-000000000001',
        userName: role === 'Leader' ? 'leader.one' : 'chief.one',
        roles: [role],
      },
    }),
  );
  await page.route('**/api/session/antiforgery', (route) =>
    route.fulfill({ json: { requestToken: 'test-xsrf-token' } }),
  );
  await page.route('**/api/notifications/unread-count', (route) =>
    route.fulfill({ json: { count: 0 } }),
  );
  await page.route(`**${feedbackPath}/**`, (route) => {
    const request = route.request();
    const path = new URL(request.url()).pathname;
    let response: MockResponse;
    if (request.method() === 'GET' && path === contextPath) {
      reads += 1;
      response = options.context?.(reads) ?? { status: 200, body: context(role) };
    } else if (request.method() === 'POST') {
      writes.push({ path, body: request.postDataJSON() });
      response = options.submit(writes.length);
    } else {
      return route.fallback();
    }
    return route.fulfill({ status: response.status, json: response.body });
  });

  return { get reads() { return reads; }, writes };
}
