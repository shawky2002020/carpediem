import { NgTemplateOutlet } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { afterNextRender, Component, DestroyRef, ElementRef, inject, Injector, OnInit, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { finalize } from 'rxjs';
import { toApiProblem } from '../../core/http/api.interceptor';

interface LeaderOption { userId: string; userName: string; }
interface Rating { id: string; kind: string; leaderUserId: string | null; rating: number; comment: string | null; }
interface FeedbackContext { eventId: string; eventTitle: string; canRateEvent: boolean; canRateLeaders: boolean; leaders: LeaderOption[]; ownFeedback: Rating[]; }

@Component({
  selector: 'app-event-feedback',
  imports: [NgTemplateOutlet],
  template: `<section class="feedback-page cd-reading">
    <header class="page-header">
      <h1 #pageHeading tabindex="-1">Event feedback</h1>
      @if (details(); as info) { <p class="feedback-context">{{ info.eventTitle }}</p> }
    </header>
    @if (error()) {
      <div role="alert" class="cd-alert cd-alert--error alert-error">
        <p>{{ error() }}</p>
      </div>
    }
    @if (loadError(); as message) {
      <div class="cd-alert cd-alert--error alert-error">
        <p role="alert">{{ message }}</p>
        <button #retryButton type="button" class="cd-btn cd-btn--secondary"
          (click)="!saving() && load(retryButton)" [attr.aria-disabled]="loading() || !!saving()">
          Retry loading feedback
        </button>
      </div>
    }
    @if (success()) {
      <div role="status" class="cd-alert cd-alert--success alert-success">
        <p>{{ success() }}</p>
      </div>
    }
    @if (loading()) {
      <div role="status" class="cd-loading-state">
        <p>Loading feedback…</p>
      </div>
    }
    <ng-template #ratingScale let-subject let-locked="locked">
      <fieldset class="rating-scale" [disabled]="locked">
        <legend>Rating <span class="cd-visually-hidden">for {{ subject }}</span></legend>
        <div class="rating-options">
          @for (value of ratings; track value) {
            <label><input type="radio" name="rating" [value]="value" required />
              <span>{{ value }}<span class="cd-visually-hidden"> of 5</span></span>
            </label>
          }
        </div>
      </fieldset>
    </ng-template>
    @if (details(); as info) {
      @if (!info.canRateEvent && !info.canRateLeaders) {
        <div class="cd-callout cd-callout--info info-note">
          <p>There are no ratings available to submit for this event right now.</p>
        </div>
      }
      @if (info.canRateEvent && !rated(null, info)) {
        @let locked = saving() === 'event' || conflicts().has(null);
        <form class="feedback-form" (submit)="submit($event, null)">
          <h2>Rate this Event</h2>
          <ng-container [ngTemplateOutlet]="ratingScale" [ngTemplateOutletContext]="{ $implicit: info.eventTitle, locked }" />
          <div class="field">
            <label for="event-comment">Comment (optional)</label>
            <textarea id="event-comment" name="comment" maxlength="500" [readOnly]="locked"></textarea>
          </div>
          @if (conflicts().has(null)) { <p>Reload feedback to see the submitted rating.</p> }
          <button type="submit" class="cd-btn cd-btn--primary" [disabled]="!!saving() || loading() || locked">
            {{ saving() === 'event' ? 'Submitting…' : 'Submit rating' }}
          </button>
        </form>
      }
      @if (info.canRateLeaders) {
        @for (leader of info.leaders; track leader.userId) {
          @if (!rated(leader.userId, info)) {
            @let locked = saving() === leader.userId || conflicts().has(leader.userId);
            <form class="feedback-form" (submit)="submit($event, leader.userId)">
              <h2>Rate {{ leader.userName }}</h2>
              <ng-container [ngTemplateOutlet]="ratingScale" [ngTemplateOutletContext]="{ $implicit: leader.userName, locked }" />
              <div class="field">
                <label [for]="'comment-' + leader.userId">Comment (optional)</label>
                <textarea [id]="'comment-' + leader.userId" name="comment" maxlength="500" [readOnly]="locked"></textarea>
              </div>
              @if (conflicts().has(leader.userId)) { <p>Reload feedback to see the submitted rating.</p> }
              <button type="submit" class="cd-btn cd-btn--primary" [disabled]="!!saving() || loading() || locked">
                {{ saving() === leader.userId ? 'Submitting…' : 'Submit rating' }}
              </button>
            </form>
          }
        }
      }
      @if (info.ownFeedback.length) {
        <div class="submitted-section">
          <h2 #submittedHeading tabindex="-1">Your submitted ratings</h2>
          <ul class="submitted-list">@for (item of info.ownFeedback; track item.id) {
            <li class="submitted-item">
              <div class="submitted-header">
                <strong>{{ item.kind }}:</strong>
                <span class="cd-badge cd-badge--success">★ {{ item.rating }} of 5</span>
              </div>
              @if (item.comment) { <p class="submitted-comment">{{ item.comment }}</p> }
            </li>
          }</ul>
        </div>
      }
    }
  </section>`,
  styleUrl: './event-feedback.component.scss',
})
export class EventFeedbackComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly route = inject(ActivatedRoute);
  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);
  private readonly pageHeading = viewChild<ElementRef<HTMLElement>>('pageHeading');
  private readonly submittedHeading = viewChild<ElementRef<HTMLElement>>('submittedHeading');
  protected readonly ratings = [1, 2, 3, 4, 5];
  protected readonly details = signal<FeedbackContext | null>(null);
  protected readonly loading = signal(false);
  protected readonly saving = signal<string | null>(null);
  protected readonly conflicts = signal<ReadonlySet<string | null>>(new Set());
  protected readonly error = signal('');
  protected readonly loadError = signal('');
  protected readonly success = signal('');
  private get eventId(): string { return this.route.snapshot.paramMap.get('eventId') ?? ''; }
  ngOnInit(): void { this.load(); }
  protected rated(leaderId: string | null, info: FeedbackContext): boolean {
    return info.ownFeedback.some(item => item.leaderUserId === leaderId);
  }
  protected load(focusScope?: HTMLElement): void {
    if (this.loading()) return;
    this.loading.set(true);
    this.http.get<FeedbackContext>(`/api/events/${this.eventId}/feedback/context`)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.loading.set(false)))
      .subscribe({
        next: data => {
          this.details.set(data);
          this.loadError.set('');
          if (focusScope) this.focusAfterRender(focusScope);
        },
        error: err => this.loadError.set(toApiProblem(err, 'Feedback could not be loaded.').title),
      });
  }

  protected submit(event: Event, leaderId: string | null): void {
    event.preventDefault();
    const info = this.details();
    if (!info || this.loading() || this.saving() || this.conflicts().has(leaderId) || this.rated(leaderId, info)) return;
    const form = event.currentTarget as HTMLFormElement;
    const data = new FormData(form);
    this.error.set('');
    this.success.set('');
    this.saving.set(leaderId ?? 'event');
    const path = leaderId ? `leaders/${leaderId}` : 'event';
    this.http.post<Rating>(`/api/events/${this.eventId}/feedback/${path}`, {
      rating: Number(data.get('rating')), comment: String(data.get('comment') ?? ''),
    }).pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.saving.set(null))).subscribe({
      next: rating => {
        this.details.set({ ...info, ownFeedback: [...info.ownFeedback, rating] });
        this.success.set('Rating submitted.');
        this.focusAfterRender(form);
      },
      error: err => {
        const problem = toApiProblem(err, 'Rating could not be submitted.');
        if (problem.status === 409 && problem.code === 'feedback_already_submitted') {
          this.conflicts.update(subjects => new Set([...subjects, leaderId]));
          this.error.set('This rating was already submitted.');
          this.load(form);
          return;
        }
        this.error.set(problem.title);
      },
    });
  }

  private focusAfterRender(scope: HTMLElement): void {
    afterNextRender(() => {
      const document = scope.ownerDocument;
      if (document.activeElement === document.body || scope.contains(document.activeElement)) {
        (this.submittedHeading() ?? this.pageHeading())?.nativeElement.focus();
      }
    }, { injector: this.injector });
  }
}
