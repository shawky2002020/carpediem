import { CommonModule } from '@angular/common';
import { Component, DestroyRef, EventEmitter, HostListener, Input, OnInit, Output, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';
import { EventRescheduleService } from '../../data/event-reschedule.service';
import { RescheduleEventRequest, RescheduleEventResponse } from '../../data/event-reschedule.model';
import { EventCancellationService } from '../../../event-cancellation/event-cancellation.service';
import { toApiProblem } from '../../../../core/http/api.interceptor';

@Component({
  selector: 'app-reschedule-dialog',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './reschedule-dialog.component.html',
  styleUrl: './reschedule-dialog.component.scss',
})
export class RescheduleDialogComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly rescheduleService = inject(EventRescheduleService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly eventContext = inject(EventCancellationService);

  @Input() eventId = '';
  @Input() eventTitle = '';
  @Input() currentVersion = '';
  @Input() currentStart = '';
  @Input() currentEnd = '';

  @Output() rescheduled = new EventEmitter<RescheduleEventResponse>();
  @Output() cancelled = new EventEmitter<void>();

  readonly form: FormGroup = this.fb.group({
    newStartDateTime: ['', [Validators.required]],
    newEndDateTime: ['', [Validators.required]],
    location: ['', [Validators.maxLength(1000)]],
    pickupDetails: ['', [Validators.maxLength(1000)]],
    justification: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(500)]],
  });

  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);
  readonly liveStatus = signal<string>('');
  readonly loadingContext = signal(false);

  ngOnInit(): void {
    if (!this.eventId) {
      this.eventId = this.route.snapshot.paramMap.get('eventId') ?? '';
    }
    const state = globalThis.history?.state;
    if (state) {
      if (!this.eventTitle && state.eventTitle) this.eventTitle = state.eventTitle;
      if (!this.currentVersion && state.version) this.currentVersion = state.version;
      if (!this.currentStart && state.start) this.currentStart = state.start;
      if (!this.currentEnd && state.end) this.currentEnd = state.end;
    }
    if (this.eventId && !this.currentVersion) this.loadContext();
  }

  loadContext(): void {
    this.errorMessage.set(null);
    this.loadingContext.set(true);
    this.eventContext.getContext(this.eventId).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loadingContext.set(false)),
    ).subscribe({
      next: event => {
        this.eventTitle = event.title;
        this.currentVersion = event.version;
        this.currentStart = event.startDateTime ?? '';
        this.currentEnd = event.endDateTime ?? '';
        this.form.patchValue({
          newStartDateTime: this.currentStart.slice(0, 16),
          newEndDateTime: this.currentEnd.slice(0, 16),
          location: event.location ?? '',
          pickupDetails: event.pickupDetails ?? '',
        });
      },
      error: failure => this.errorMessage.set(toApiProblem(failure, 'Event details could not be loaded.').title),
    });
  }

  @HostListener('keydown.escape')
  onEscape(): void {
    if (!this.isSubmitting()) {
      this.cancel();
    }
  }

  cancel(): void {
    this.cancelled.emit();
    if (this.route.snapshot.paramMap.get('eventId')) {
      this.router.navigate(['/dashboard']);
    }
  }

  submitReschedule(): void {
    if (this.isSubmitting() || this.successMessage() || !this.currentVersion) return;
    this.errorMessage.set(null);
    this.successMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errorMessage.set('Please provide all required fields with a valid justification.');
      this.liveStatus.set('Validation failed. Please review the form fields.');
      return;
    }

    const { newStartDateTime, newEndDateTime, justification, location, pickupDetails } = this.form.value;

    const startDate = new Date(newStartDateTime + 'Z');
    const endDate = new Date(newEndDateTime + 'Z');
    const now = new Date();

    if (!Number.isFinite(startDate.getTime()) || startDate <= now) {
      this.errorMessage.set('New start date and time must be in the future.');
      this.liveStatus.set('Error: New start time must be in the future.');
      return;
    }

    if (!Number.isFinite(endDate.getTime()) || endDate <= startDate) {
      this.errorMessage.set('New end date and time must be after the start time.');
      this.liveStatus.set('Error: New end time must be after the start time.');
      return;
    }

    const request: RescheduleEventRequest = {
      newStartDateTime: startDate.toISOString(),
      newEndDateTime: endDate.toISOString(),
      justification: justification.trim(),
      ...(location.trim() ? { location: location.trim() } : {}),
      pickupDetails: pickupDetails.trim(),
    };

    this.isSubmitting.set(true);
    this.liveStatus.set('Submitting event reschedule...');

    this.rescheduleService
      .rescheduleEvent(this.eventId, request, this.currentVersion)
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: (response) => {
          const message = response.rosterPreserved
            ? 'Changes saved. Your roster and availability are preserved.'
            : 'Date changed. A new staffing cycle is open.';
          this.successMessage.set(message);
          this.liveStatus.set(message);
          this.rescheduled.emit(response);
        },
        error: (err) => {
          if (err.status === 412) this.currentVersion = '';
          const detail = err?.error?.detail ?? err?.error?.title ?? 'Failed to reschedule event. Please try again.';
          this.errorMessage.set(detail);
          this.liveStatus.set(`Error: ${detail}`);
        },
      });
  }
}
