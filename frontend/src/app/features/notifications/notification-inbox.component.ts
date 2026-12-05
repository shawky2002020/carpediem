import { Component, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { SessionService } from '../../core/auth/session.service';
import { NotificationInboxItem, NotificationInboxService } from './notification-inbox.service';
import { readNotificationContext } from './notification-context';

export interface NotificationGroup {
  label: string;
  items: NotificationInboxItem[];
}

@Component({
  selector: 'app-notification-inbox',
  imports: [CommonModule, RouterLink],
  templateUrl: './notification-inbox.component.html',
  styleUrl: './notification-inbox.component.scss',
})
export class NotificationInboxComponent {
  protected readonly inbox = inject(NotificationInboxService);
  private readonly session = inject(SessionService);

  readonly groupedNotifications = computed<NotificationGroup[]>(() => {
    const items = this.inbox.items();
    if (items.length === 0) return [];

    const now = Date.now();
    const oneDayMs = 24 * 60 * 60 * 1000;
    const sevenDaysMs = 7 * oneDayMs;

    const todayItems: NotificationInboxItem[] = [];
    const thisWeekItems: NotificationInboxItem[] = [];
    const olderItems: NotificationInboxItem[] = [];

    for (const item of items) {
      const created = new Date(item.createdAt).getTime();
      const diff = now - created;

      if (diff <= oneDayMs) {
        todayItems.push(item);
      } else if (diff <= sevenDaysMs) {
        thisWeekItems.push(item);
      } else {
        olderItems.push(item);
      }
    }

    const groups: NotificationGroup[] = [];
    if (todayItems.length > 0) groups.push({ label: 'Today', items: todayItems });
    if (thisWeekItems.length > 0) groups.push({ label: 'Last 7 days', items: thisWeekItems });
    if (olderItems.length > 0) groups.push({ label: 'Older', items: olderItems });

    return groups;
  });

  protected title(item: NotificationInboxItem): string {
    switch (item.notificationType) {
      case 'ChiefLeaderAppointment': return 'Chief Leader appointment';
      case 'ChiefLeaderDeclined': return 'Chief Leader declined';
      case 'ChiefLeaderHandoffAccepted': return 'Chief Leader handoff accepted';
      case 'EventPublished': return 'Event published';
      case 'PersonalEventInvitation': return 'Personal event invitation';
      case 'VolunteerSelected': return 'You were selected for a team';
      case 'DirectLeaderAssigned': return 'You were assigned to a team';
      case 'TeamMemberCancelled': return 'Team member cancelled';
      case 'ReplacementLeaderAssigned': return 'You were selected as a replacement';
      case 'EventRescheduled':
        return readNotificationContext(item.contextPayload)['rosterPreserved'] === true
          ? 'Event logistics updated' : 'Event rescheduled';
      case 'EventCancelled': return 'Event cancelled';
      default: return 'Notification';
    }
  }

  protected details(item: NotificationInboxItem): string {
    const payload = readNotificationContext(item.contextPayload);
    const eventTitle = typeof payload['eventTitle'] === 'string' ? payload['eventTitle'] : 'this event';
    const volunteerName = typeof payload['volunteerName'] === 'string' ? payload['volunteerName'] : null;
    const justification = typeof payload['justification'] === 'string' ? payload['justification'] : null;
    if (item.notificationType === 'TeamMemberCancelled') {
      return `${volunteerName ?? 'A team member'} cancelled their assignment for ${eventTitle}${justification ? `. Reason: ${justification}` : '.'}`;
    }
    if (item.notificationType === 'EventRescheduled') {
      if (payload['rosterPreserved'] === true) {
        const pickup = typeof payload['pickupDetails'] === 'string' ? payload['pickupDetails'] : null;
        const location = typeof payload['location'] === 'string' ? payload['location'] : null;
        const start = typeof payload['newStart'] === 'string' ? this.date(payload['newStart']) : null;
        return [eventTitle + ' has updated logistics.', start, location, pickup].filter(Boolean).join(' ');
      }
      const newStart = typeof payload['newStart'] === 'string' ? this.date(payload['newStart']) : null;
      return `${eventTitle} has a new schedule${newStart ? ` starting ${newStart}` : ''}${justification ? `. Reason: ${justification}` : '.'}`;
    }
    if (item.notificationType === 'EventCancelled') {
      const reason = typeof payload['reason'] === 'string' ? payload['reason'] : null;
      return `${eventTitle} was cancelled${reason ? `. Reason: ${reason}` : '.'}`;
    }
    return `Event: ${eventTitle}`;
  }

  protected date(value: string): string {
    const parsed = new Date(value);
    return Number.isNaN(parsed.getTime()) ? value : new Intl.DateTimeFormat('en', {
      timeZone: 'Africa/Cairo', dateStyle: 'medium', timeStyle: 'short',
    }).format(parsed) + ' Cairo';
  }

  protected getContextualAction(item: NotificationInboxItem): { label: string; link: string[] } | null {
    const eventId = item.eventId;
    switch (item.notificationType) {
      case 'VolunteerSelected':
      case 'DirectLeaderAssigned':
      case 'ReplacementLeaderAssigned':
        return this.session.isLeader() && eventId ? { label: 'View assignment', link: ['/events', eventId, 'my-assignment'] } : null;
      case 'EventRescheduled':
        if (readNotificationContext(item.contextPayload)['rosterPreserved'] === true) {
          return this.session.isLeader() && eventId
            ? { label: 'View event', link: ['/events', eventId, 'availability'] } : null;
        }
        return this.session.isLeader() && eventId ? { label: 'Update availability', link: ['/events', eventId, 'availability'] } : null;
      case 'ChiefLeaderAppointment':
        return this.session.isChiefLeader() ? { label: 'Review appointments', link: ['/my-appointments'] } : null;
      case 'EventPublished':
      case 'PersonalEventInvitation':
        return this.session.isLeader() && eventId ? { label: 'Declare availability', link: ['/events', eventId, 'availability'] } : null;
      default:
        return null;
    }
  }
}
