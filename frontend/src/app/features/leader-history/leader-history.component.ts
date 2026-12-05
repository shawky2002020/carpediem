import { Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CommonModule } from '@angular/common';
import { finalize } from 'rxjs';
import { ApiProblem, toApiProblem } from '../../core/http/api.interceptor';
import { LeaderHistory, LeaderHistoryEntry } from './data/leader-history.model';
import { LeaderHistoryService } from './data/leader-history.service';

@Component({
  selector: 'app-leader-history',
  imports: [CommonModule, RouterLink],
  templateUrl: './leader-history.component.html',
  styleUrl: './leader-history.component.scss',
})
export class LeaderHistoryComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(LeaderHistoryService);

  readonly history = signal<LeaderHistory | null>(null);
  readonly loading = signal(true);
  readonly problem = signal<ApiProblem | null>(null);
  readonly eventId = signal<string | null>(null);
  readonly isOwn = signal(true);
  readonly viewedLeaderId = signal<string | null>(null);
  readonly photoFailed = signal(false);

  ngOnInit(): void {
    this.route.paramMap.subscribe(params => {
      this.eventId.set(params.get('eventId'));
      const leaderId = params.get('leaderId');
      this.isOwn.set(!leaderId);
      this.viewedLeaderId.set(leaderId);
      this.load(leaderId);
    });
  }

  load(leaderId = this.route.snapshot.paramMap.get('leaderId')): void {
    this.loading.set(true);
    this.problem.set(null);
    this.history.set(null);
    this.photoFailed.set(false);
    const request = leaderId
      ? this.service.getLeader(leaderId, this.eventId() ?? undefined)
      : this.service.getOwn();
    request.pipe(finalize(() => this.loading.set(false))).subscribe({
      next: history => this.history.set(history),
      error: error => this.problem.set(toApiProblem(error, 'Leader history could not be loaded.')),
    });
  }

  photoUrl(userId: string): string {
    if (this.isOwn()) return '/api/profile/me/photo';
    const eventId = this.eventId();
    const path = '/api/leaders/' + encodeURIComponent(userId) + '/photo';
    return eventId ? path + '?eventId=' + encodeURIComponent(eventId) : path;
  }

  effectiveDate(entry: LeaderHistoryEntry): string {
    return this.calendarDate(entry.effectiveEventDate);
  }

  calendarDate(value: string): string {
    const day = new Date(value.slice(0, 10) + 'T12:00:00Z');
    if (Number.isNaN(day.getTime())) return value;
    return new Intl.DateTimeFormat('en', {
      timeZone: 'Africa/Cairo', dateStyle: 'medium',
    }).format(day);
  }

  dateTime(value: string): string {
    return new Intl.DateTimeFormat('en', {
      timeZone: 'Africa/Cairo', dateStyle: 'medium', timeStyle: 'short',
    }).format(new Date(value)) + ' Cairo';
  }
}
