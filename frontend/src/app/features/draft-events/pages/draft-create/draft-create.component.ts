import { Component, DestroyRef, HostListener, inject, signal, ViewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { ApiProblem, toApiProblem } from '../../../../core/http/api.interceptor';
import { DraftEventFormComponent } from '../../components/draft-event-form.component';
import { DraftEventsService, DraftProposalResponse, DraftWrite } from '../../data/draft-events.service';

@Component({
  selector: 'app-draft-create',
  imports: [DraftEventFormComponent, FormsModule],
  templateUrl: './draft-create.component.html',
  styleUrl: './draft-create.component.scss',
})
export class DraftCreateComponent {
  private readonly drafts = inject(DraftEventsService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly intentKey = crypto.randomUUID();
  private pending: DraftWrite | null = null;
  private completed = false;
  private appliedProposalId?: string;

  @ViewChild(DraftEventFormComponent) form?: DraftEventFormComponent;
  readonly saving = signal(false);
  readonly uncertain = signal(false);
  readonly problem = signal<ApiProblem | null>(null);
  readonly copilotEnabled = signal(false);
  readonly proposing = signal(false);
  readonly proposal = signal<DraftProposalResponse | null>(null);
  readonly proposalProblem = signal<string | null>(null);
  readonly applied = signal(false);
  readonly example = 'Draft Blue Lantern at Cedar Hall tomorrow from 14:00 to 16:00.';
  description = '';

  constructor() {
    this.drafts.copilotAvailability().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: value => this.copilotEnabled.set(value.enabled),
      error: () => this.copilotEnabled.set(false),
    });
  }

  changeDescription(description: string): void {
    this.description = description;
    this.proposal.set(null);
    this.proposalProblem.set(null);
  }

  suggest(): void {
    if (!this.description.trim() || this.description.length > 1500 || this.proposing() || this.saving() || this.uncertain()) return;
    this.proposing.set(true);
    this.proposal.set(null);
    this.proposalProblem.set(null);
    this.drafts.proposeDraft(this.description.trim())
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => this.proposing.set(false)))
      .subscribe({
        next: proposal => this.proposal.set(proposal),
        error: error => this.proposalProblem.set(toApiProblem(error, 'Draft assistance is unavailable. Retry or enter the details manually.').title),
      });
  }

  review(response: DraftProposalResponse): void {
    if (!this.form || this.saving() || this.uncertain() || response.proposal.status === 'unsupported') return;
    this.problem.set(null);
    this.form.applyProposal(response.proposal);
    this.appliedProposalId = response.correlationId;
    this.applied.set(true);
    this.proposal.set(null);
  }

  save(write: DraftWrite): void {
    if (this.saving() || this.uncertain()) return;
    this.pending = structuredClone(write);
    this.submitPending();
  }

  retry(): void {
    if (!this.pending || this.saving()) return;
    this.submitPending();
  }

  cancel(): void {
    void this.router.navigate(['/draft-events']);
  }

  canDeactivate(): boolean {
    return this.completed || !this.form?.dirty || window.confirm('Discard this unfinished Draft Event?');
  }

  @HostListener('window:beforeunload', ['$event'])
  beforeUnload(event: BeforeUnloadEvent): void {
    if (this.completed || !this.form?.dirty) return;
    event.preventDefault();
    event.returnValue = '';
  }

  private submitPending(): void {
    if (!this.pending) return;
    this.saving.set(true);
    this.problem.set(null);
    const create = this.appliedProposalId
      ? this.drafts.createDraft(this.pending, this.intentKey, this.appliedProposalId)
      : this.drafts.createDraft(this.pending, this.intentKey);
    create
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: draft => {
          this.completed = true;
          this.form?.markSaved();
          void this.router.navigate(['/draft-events', draft.id], { state: { notice: 'Draft Event created.' } });
        },
        error: error => {
          if (error.status === 0 || error.status >= 500) {
            this.uncertain.set(true);
            this.problem.set({ type: '', title: 'The save outcome is uncertain. Retry the same request to confirm it.',
              status: error.status, code: 'unexpected_error', traceId: error.error?.traceId ?? '' });
            return;
          }
          if (error.status === 409) this.uncertain.set(true);
          this.problem.set(toApiProblem(error, 'The Draft could not be saved. Your entries are still here.'));
          if (error.status !== 409) this.pending = null;
        },
      });
  }
}
