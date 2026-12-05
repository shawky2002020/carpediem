import { LoadingPlaceholderComponent } from '../../../../shared/components/loading-placeholder/loading-placeholder.component';
import { IconComponent } from '../../../../shared/components/icon/icon.component';
import { Component, ElementRef, HostListener, inject, OnInit, signal, ViewChild } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { ApiProblem, toApiProblem } from '../../../../core/http/api.interceptor';
import { DraftEventFormComponent } from '../../components/draft-event-form.component';
import { DraftEvent, DraftEventsService, DraftWrite } from '../../data/draft-events.service';
import { ChiefLeaderAppointment, ChiefLeaderAppointmentService } from '../../../chief-leader-appointment/data/chief-leader-appointment.service';

@Component({
  selector: 'app-draft-edit',
  imports: [LoadingPlaceholderComponent, IconComponent, DraftEventFormComponent, RouterLink],
  templateUrl: './draft-edit.component.html',
  styleUrl: './draft-edit.component.scss',
})
export class DraftEditComponent implements OnInit {
  private readonly drafts = inject(DraftEventsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly appointments = inject(ChiefLeaderAppointmentService);
  private readonly id = this.route.snapshot.paramMap.get('id')!;

  @ViewChild(DraftEventFormComponent) form?: DraftEventFormComponent;
  @ViewChild('publishDialog') publishDialog?: ElementRef<HTMLDialogElement>;
  readonly draft = signal<DraftEvent | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly savedNotice = signal<string | null>(globalThis.history.state?.notice ?? null);
  readonly problem = signal<ApiProblem | null>(null);
  readonly chiefLeaderAppointment = signal<ChiefLeaderAppointment | null>(null);
  readonly appointmentLoading = signal(true);
  readonly appointmentProblem = signal(false);
  readonly publishing = signal(false);
  readonly publishProblem = signal<ApiProblem | null>(null);
  readonly publishedNotice = signal<string | null>(null);

  openPublishDialog(): void {
    this.publishProblem.set(null);
    this.publishDialog?.nativeElement.showModal?.();
  }

  cancelPublish(): void {
    if (!this.publishing()) this.closePublishDialog();
  }

  private closePublishDialog(): void {
    this.publishDialog?.nativeElement.close?.();
  }

  publish(): void {
    const current = this.draft();
    if (!current || this.publishing() || this.saving()) return;
    this.publishing.set(true);
    this.publishProblem.set(null);
    this.drafts.publishDraftEvent(current.id, current.version)
      .pipe(finalize(() => this.publishing.set(false)))
      .subscribe({
        next: published => {
          this.closePublishDialog();
          this.draft.set({
            ...current,
            status: 'Published',
            version: published.version,
          });
          this.publishedNotice.set('Event published successfully. Volunteers can now submit availability.');
        },
        error: error => {
          this.closePublishDialog();
          this.publishProblem.set(toApiProblem(error, 'The Event could not be published.'));
        },
      });
  }

  ngOnInit(): void { this.load(); }

  load(): void {
    this.loading.set(true);
    this.problem.set(null);
    this.drafts.getDraft(this.id).subscribe({
      next: draft => {
        this.draft.set(draft);
        this.loading.set(false);
        this.loadAppointment(draft.id);
      },
      error: error => {
        this.problem.set(toApiProblem(error, 'The Draft Event could not be opened.'));
        this.loading.set(false);
      },
    });
  }

  loadAppointment(eventId: string): void {
    this.appointmentLoading.set(true);
    this.appointmentProblem.set(false);
    this.appointments.getContext(eventId)
      .pipe(finalize(() => this.appointmentLoading.set(false)))
      .subscribe({
        next: value => this.chiefLeaderAppointment.set(value.currentAppointment),
        error: () => {
          this.chiefLeaderAppointment.set(null);
          this.appointmentProblem.set(true);
        },
      });
  }

  save(write: DraftWrite): void {
    const current = this.draft();
    if (!current || this.saving()) return;
    this.saving.set(true);
    this.problem.set(null);
    this.savedNotice.set(null);
    this.drafts.updateDraft(current.id, { ...write, version: current.version })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: updated => {
          this.draft.set(updated);
          this.form?.markSaved();
          this.savedNotice.set('Draft Event saved.');
        },
        error: error => this.problem.set(toApiProblem(error,
          'The Draft could not be saved. Your entries are still here.')),
      });
  }

  cancel(): void {
    void this.router.navigate(['/draft-events']);
  }

  canDeactivate(): boolean {
    return !this.form?.dirty || window.confirm('Discard your unsaved Draft Event changes?');
  }

  @HostListener('window:beforeunload', ['$event'])
  beforeUnload(event: BeforeUnloadEvent): void {
    if (!this.form?.dirty) return;
    event.preventDefault();
    event.returnValue = '';
  }
}
