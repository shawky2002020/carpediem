import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

test.use({ screenshot: process.env['CARPEDIEM_UI_REVIEW'] ? 'on' : 'only-on-failure' });

const leaderId = '40000000-0000-0000-0000-000000000101';
const eventId = '70000000-0000-0000-0000-000000000101';
const demoProfile = {
  fullName: 'Fatma Abdelrahman', phone: '+20 100 555 0101', email: 'fatma@example.com',
  roles: ['Leader'], joinedAt: '2026-11-12T07:00:00Z', location: 'Maadi, Cairo',
  skills: 'First aid, organizing', languages: 'Arabic, English', school: null,
  schoolNotApplicable: true, university: 'Cairo University', universityNotApplicable: false, hasPhoto: false,
};
const activity = {
  announcements: 12, invitations: 3, timesAvailable: 10, timesSelected: 9, confirmedPlacements: 10,
  lastEventDate: '2026-11-24', attendanceRate: 89, commitmentRate: 80,
};

test('Leader profile presents contact details, participation, and shared feedback', async ({ page }) => {
  await page.route('**/api/**', async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === '/api/session/me') return route.fulfill({
      json: { userId: leaderId, userName: 'fatma', roles: ['Leader'], requiresPhotoSetup: false },
    });
    if (path === '/api/session/antiforgery') return route.fulfill({ json: { requestToken: 'synthetic' } });
    if (path === '/api/notifications/unread-count') return route.fulfill({ json: { count: 0 } });
    if (path === '/api/profile/me') return route.fulfill({ json: {
      userId: leaderId, userName: 'fatma', profile: demoProfile, activity, events: [],
      eventsAttended: 8, noShows: 1, selfCancellations: 1,
      ratings: [{ id: eventId, eventId, eventTitle: 'Maadi Community Day', rating: 5,
        sharedComment: 'Clear briefing before the activity.', submittedAt: '2026-11-24T12:00:00Z' }],
      reviewedIncidents: [],
    } });
    return route.fulfill({ status: 404 });
  });

  await page.goto('/profile');
  await expect(page.getByRole('heading', { name: 'Fatma Abdelrahman' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'fatma@example.com' })).toHaveAttribute('href', 'mailto:fatma@example.com');
  await expect(page.getByText('89%', { exact: true })).toBeVisible();
  await expect(page.getByText('80%', { exact: true })).toBeVisible();
  await expect(page.getByText('Clear briefing before the activity.')).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Reviewed incidents' })).toHaveCount(0);

  const contact = page.getByRole('link', { name: '+20 100 555 0101' });
  await contact.focus();
  await page.keyboard.press('Tab');
  await expect(page.getByRole('link', { name: 'fatma@example.com' })).toBeFocused();

  const widths = await page.evaluate(() => ({ screen: window.innerWidth, document: document.documentElement.scrollWidth }));
  expect(widths.document).toBeLessThanOrEqual(widths.screen);
  const result = await new AxeBuilder({ page }).include('.leader-history')
    .withTags(['wcag2a', 'wcag2aa', 'wcag21aa', 'wcag22aa']).analyze();
  expect(result.violations.map(item => item.id)).toEqual([]);
});

test('assigned Chief sends one personal invitation from team selection', async ({ page }) => {
  let sends = 0;
  await page.route('**/api/**', async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === '/api/session/me') return route.fulfill({
      json: { userId: 'chief', userName: 'omar', roles: ['ChiefLeader'] },
    });
    if (path === '/api/session/antiforgery') return route.fulfill({ json: { requestToken: 'synthetic' } });
    if (path === '/api/notifications/unread-count') return route.fulfill({ json: { count: 0 } });
    const eventPrefix = '/api/events/' + eventId;
    if (path === eventPrefix + '/team-selection') return route.fulfill({ json: {
      eventId, staffingCycleId: 'cycle', eventTitle: 'Maadi Community Day', location: 'Maadi',
      startDateTime: '2027-01-02T07:00:00Z', endDateTime: '2027-01-02T11:00:00Z',
      isWindowOpen: true, canInvite: true, invitedLeaderIds: [], activeTeam: [],
      availableCandidates: [],
    } });
    if (path === eventPrefix + '/direct-assignment/candidates') return route.fulfill({ json: {
      eventId, staffingCycleId: 'cycle', isWindowOpen: true,
      candidates: [{ userId: leaderId, userName: 'fatma', availabilityStatus: 'NotAvailable', declaredAt: '2026-12-01T07:00:00Z' }],
    } });
    if (path === eventPrefix + '/invitations/' + leaderId && route.request().method() === 'POST') {
      sends++;
      return route.fulfill({ status: 201, json: { id: 'invitation' } });
    }
    return route.fulfill({ status: 404 });
  });
  await page.goto('/events/' + eventId + '/team-selection');
  const button = page.getByRole('button', { name: 'Invite fatma' });
  await button.focus();
  await expect(button).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('button', { name: 'Invitation sent to fatma' })).toBeDisabled();
  await expect(page.getByText('Personal invitation sent to fatma.')).toBeVisible();
  await expect(page.getByText('Not Available', { exact: true })).toBeVisible();
  expect(sends).toBe(1);
});

test('Admin updates pickup details and can read the same-day confirmation', async ({ page }) => {
  const eventPath = `/api/events/${eventId}`;
  const now = Date.now();
  const start = new Date(now + 48 * 60 * 60 * 1000).toISOString();
  const end = new Date(now + 50 * 60 * 60 * 1000).toISOString();
  const logistics = Promise.withResolvers<void>();
  await page.route('**/api/**', async route => {
    const path = new URL(route.request().url()).pathname;
    if (path === '/api/session/me') return route.fulfill({
      json: { userId: 'admin', userName: 'nour', roles: ['Admin'] },
    });
    if (path === '/api/session/antiforgery') return route.fulfill({ json: { requestToken: 'synthetic' } });
    if (path === '/api/notifications/unread-count') return route.fulfill({ json: { count: 0 } });
    if (path === `${eventPath}/cancellation`) {
      await logistics.promise;
      return route.fulfill({ json: {
        eventId, title: 'Maadi Community Day', status: 'Published', version: 'version',
        startDateTime: start, endDateTime: end, location: 'Community hall', pickupDetails: 'West gate',
      } });
    }
    if (path === `${eventPath}/reschedule`) return route.fulfill({ json: { rosterPreserved: true } });
    return route.fulfill({ status: 404 });
  });

  await page.goto(`/events/${eventId}/reschedule`);
  const pickup = page.getByLabel('Pickup or meeting details');
  try {
    await expect(page.getByText('Loading event details…')).toBeVisible();
    await expect(pickup).toHaveCount(0);
  } finally {
    logistics.resolve();
  }
  await expect(pickup).toHaveValue('West gate');
  await expect(page.getByLabel('Location', { exact: true })).toHaveValue('Community hall');
  await pickup.fill('Meet at the north gate');
  await page.getByLabel('Administrative Justification').fill('The west gate is closed for maintenance.');
  const submitted = page.waitForRequest(request => request.url().endsWith(`${eventPath}/reschedule`));
  await page.getByRole('button', { name: 'Save changes' }).click();
  expect((await submitted).postDataJSON()).toMatchObject({ pickupDetails: 'Meet at the north gate' });
  await expect(page.getByText('Changes saved. Your roster and availability are preserved.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Done' })).toBeEnabled();
});
