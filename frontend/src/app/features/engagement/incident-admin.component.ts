import { HttpClient } from '@angular/common/http';
import { afterNextRender, Component, DestroyRef, inject, Injector, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { toApiProblem } from '../../core/http/api.interceptor';

interface Incident { id: string; eventTitle: string; reporterUserName: string; title: string; description: string; occurredAt: string; reportedAt: string; reviewedAt: string | null; reviewNote: string | null; }
interface IncidentPage { items: Incident[]; page: number; pageSize: number; hasMore: boolean; }
interface SavedReview { id: string; reviewedAt: string; reviewNote: string | null; }

@Component({
  selector: 'app-incident-admin',
  template: `<section class="incident-admin-page cd-reading">
    <header class="page-header">
      <h1 #pageHeading tabindex="-1">Incident review</h1>
      <p class="subtitle">Read incident reports and record follow-up.</p>
    </header>
    @if (error()) {
      <div role="alert" class="cd-alert cd-alert--error alert-error">
        <p>{{ error() }}</p>
      </div>
    }
    @if (loadFailure(); as failure) {
      <div class="cd-alert cd-alert--error alert-error">
        <p role="alert">{{ failure.message }}</p>
        <button #retryButton type="button" class="cd-btn cd-btn--secondary"
          (click)="!busy() && load(failure.page, pageHeading, retryButton)"
          [attr.aria-disabled]="loading() || !!busy()">
          Retry loading incidents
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
        <p>Loading incidents…</p>
      </div>
    }
    @if (!loading() && !loadFailure() && !items().length) {
      <div class="cd-empty-state empty-state">
        <p>No incidents reported yet.</p>
      </div>
    }
    <ul class="incidents-list">@for (item of items(); track item.id) {
      <li class="incident-card">
        <div class="card-top">
          <div>
            <h2 #incidentHeading tabindex="-1">{{ item.title }}</h2>
            <p class="meta-line">{{ item.eventTitle }} · Reported by <strong>{{ item.reporterUserName }}</strong></p>
          </div>
          <span class="cd-badge status-pill" [class.cd-badge--success]="!!item.reviewedAt" [class.cd-badge--warning]="!item.reviewedAt" [class.reviewed]="!!item.reviewedAt">
            <span class="cd-badge__dot"></span>
            {{ item.reviewedAt ? 'Reviewed' : 'Pending Review' }}
          </span>
        </div>
        <p class="incident-desc">{{ item.description }}</p>
        <p class="meta-sub">Occurred: <time class="cd-tabular" [attr.datetime]="item.occurredAt">{{ formatDate(item.occurredAt) }}</time></p>
        @if (item.reviewedAt) {
          <div class="cd-callout cd-callout--success review-summary">
            <p><strong>Reviewed.</strong> @if (item.reviewNote) { {{ item.reviewNote }} }</p>
          </div>
        } @else {
          <form class="review-form" (submit)="review($event, item, incidentHeading, pageHeading)">
            <label [for]="'note-' + item.id">Review note (optional)</label>
            <textarea [id]="'note-' + item.id" name="note" maxlength="1000"
              [readOnly]="busy() === item.id || conflicts().has(item.id)"></textarea>
            @if (conflicts().has(item.id)) {
              <p>Reload incidents to see the saved review.</p>
            }
            <button type="submit" class="cd-btn cd-btn--sm cd-btn--primary"
              [disabled]="!!busy() || loading() || conflicts().has(item.id)">
              {{ busy() === item.id ? 'Saving…' : 'Mark reviewed' }}
            </button>
          </form>
        }
      </li>
    }</ul>
    @if (page() > 1 || hasMore()) { <nav aria-label="Incident pages" class="pagination-nav">
      <button type="button" class="cd-btn cd-btn--sm cd-btn--secondary" [disabled]="page() === 1 || loading() || !!busy()" (click)="load(page() - 1)">Previous</button>
      <span class="page-indicator cd-tabular">Page {{ page() }}</span>
      <button type="button" class="cd-btn cd-btn--sm cd-btn--secondary" [disabled]="!hasMore() || loading() || !!busy()" (click)="load(page() + 1)">Next</button>
    </nav> }
  </section>`,
  styleUrl: './incident-admin.component.scss',
})
export class IncidentAdminComponent implements OnInit {
  private readonly http = inject(HttpClient);
  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly items = signal<Incident[]>([]);
  protected readonly loading = signal(false);
  protected readonly page = signal(1);
  protected readonly hasMore = signal(false);
  protected readonly busy = signal<string | null>(null);
  protected readonly conflicts = signal<ReadonlySet<string>>(new Set());
  protected readonly error = signal('');
  protected readonly loadFailure = signal<{ page: number; message: string } | null>(null);
  protected readonly success = signal('');

  ngOnInit(): void { this.load(); }

  protected load(page = this.page(), focusTarget?: HTMLElement, focusScope?: HTMLElement, fallback?: HTMLElement): void {
    if (this.loading()) return;
    this.loading.set(true);
    this.http.get<IncidentPage>(`/api/admin/incidents?page=${page}`)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.loading.set(false)))
      .subscribe({
        next: data => {
          this.items.set(data.items);
          this.page.set(data.page);
          this.hasMore.set(data.hasMore);
          this.loadFailure.set(null);
          if (focusTarget && focusScope) this.focusAfterRender(focusTarget, focusScope, fallback);
        },
        error: err => this.loadFailure.set({ page, message: toApiProblem(err, 'Incidents could not be loaded.').title }),
      });
  }

  protected review(event: Event, item: Incident, heading: HTMLElement, pageHeading: HTMLElement): void {
    event.preventDefault();
    if (this.busy() || this.loading() || item.reviewedAt || this.conflicts().has(item.id)) return;
    const form = event.currentTarget as HTMLFormElement;
    const note = String(new FormData(form).get('note') ?? '');
    this.error.set('');
    this.success.set('');
    this.busy.set(item.id);
    this.http.post<SavedReview>(`/api/admin/incidents/${item.id}/review`, { note })
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.busy.set(null)))
      .subscribe({
        next: review => {
          this.items.update(items => items.map(incident => incident.id === review.id
            ? { ...incident, reviewedAt: review.reviewedAt, reviewNote: review.reviewNote }
            : incident));
          this.success.set('Incident marked reviewed.');
          this.focusAfterRender(heading, form);
        },
        error: err => {
          const problem = toApiProblem(err, 'Review could not be saved.');
          if (problem.status === 409 && problem.code === 'incident_already_reviewed') {
            this.conflicts.update(ids => new Set([...ids, item.id]));
            this.error.set('This incident was already reviewed.');
            this.load(this.page(), heading, form, pageHeading);
            return;
          }
          this.error.set(problem.title);
        },
      });
  }

  private focusAfterRender(target: HTMLElement, scope: HTMLElement, fallback?: HTMLElement): void {
    afterNextRender(() => {
      const document = target.ownerDocument;
      if (document.activeElement === document.body || scope.contains(document.activeElement)) {
        (target.isConnected ? target : fallback)?.focus();
      }
    }, { injector: this.injector });
  }

  protected formatDate(value: string): string {
    return new Intl.DateTimeFormat('en', { timeZone: 'Africa/Cairo', dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value)) + ' Cairo';
  }
}
