import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Component, ElementRef, inject, signal } from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, switchMap } from 'rxjs';
import { SessionService } from '../../core/auth/session.service';
import { toApiProblem } from '../../core/http/api.interceptor';
import { educationComplete, ProfileFieldsComponent, profileControls } from './profile-fields.component';
import { ProfilePhotoPickerComponent } from './profile-photo-picker.component';

interface ProfileDetails { email: string; fullName: string; phone: string; location: string; skills: string; languages: string;
  school: string | null; university: string | null; schoolNotApplicable: boolean; universityNotApplicable: boolean; version: string; photoVersion: string; }

@Component({
  selector: 'app-profile-editor',
  imports: [ReactiveFormsModule, RouterLink, ProfileFieldsComponent, ProfilePhotoPickerComponent],
  template: `
    <main class="editor" aria-labelledby="profile-editor-title">
      <h1 id="profile-editor-title">{{ setup ? 'Add your profile photo' : 'Edit your profile' }}</h1>
      <p>{{ setup ? 'Help your Chief Leader recognize you. Add a photo to continue to your workspace.' : 'Keep your personal details up to date for your team.' }}</p>
      @if (loading()) { <p role="status">Loading your profile…</p> }
      @if (error()) { <div class="cd-alert cd-alert--error" role="alert" tabindex="-1"><p>{{ error() }}</p><button class="cd-btn cd-btn--secondary" type="button" (click)="load()">Reload profile</button></div> }
      @if (saved()) { <p class="cd-alert cd-alert--success" role="status">Profile saved.</p> }
      @if (details(); as profile) {
        @if (!setup) {
          <form [formGroup]="form" (ngSubmit)="saveDetails()">
            <p>Email: {{ profile.email }} <span class="hint">Contact an Admin to change your account email.</span></p>
            <app-profile-fields [form]="form" />
            <button class="cd-btn cd-btn--primary" type="submit" [disabled]="form.invalid || !educationComplete(form) || saving()">{{ saving() ? 'Saving…' : 'Save personal details' }}</button>
          </form>
        }
        <form [formGroup]="photoForm" (ngSubmit)="savePhoto()">
          <app-profile-photo-picker (photoChange)="photo.set($event)" />
          <div class="actions"><button class="cd-btn cd-btn--primary" type="submit" [disabled]="!photo() || saving()">{{ saving() ? 'Saving…' : setup ? 'Save photo and continue' : 'Save photo' }}</button>
            @if (!setup) { <a class="cd-btn cd-btn--secondary" routerLink="/profile">Back to profile</a> }
          </div>
        </form>
      }
      @if (setup) { <button type="button" class="cd-btn cd-btn--secondary" (click)="logout()">Sign out</button> }
    </main>
  `,
  styleUrl: './profile-form.scss',
})
export class ProfileEditorComponent {
  private readonly http = inject(HttpClient);
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  protected readonly setup = inject(ActivatedRoute).snapshot.routeConfig?.path === 'profile/setup';
  protected readonly form = new FormGroup(profileControls());
  protected readonly photoForm = new FormGroup({});
  protected readonly educationComplete = educationComplete;
  protected readonly details = signal<ProfileDetails | null>(null);
  protected readonly photo = signal<File | null>(null);
  protected readonly error = signal('');
  protected readonly saved = signal(false);
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);

  constructor() { this.load(); }
  protected load(): void {
    this.error.set(''); this.loading.set(true);
    this.http.get<ProfileDetails>('/api/profile/me/details').pipe(finalize(() => this.loading.set(false))).subscribe({
      next: details => { this.details.set(details); this.form.patchValue({ ...details, school: details.school ?? '', university: details.university ?? '' }); },
      error: failure => this.fail(failure),
    });
  }
  protected saveDetails(): void {
    if (this.form.invalid || !educationComplete(this.form) || this.saving() || !this.details()) return;
    this.begin();
    this.http.put<ProfileDetails>('/api/profile/me/details', this.form.getRawValue(), { headers: this.version(this.details()!.version) })
      .pipe(finalize(() => this.saving.set(false))).subscribe({ next: details => { this.details.set(details); this.saved.set(true); }, error: failure => this.fail(failure) });
  }
  protected savePhoto(): void {
    if (!this.photo() || this.saving() || !this.details()) return;
    this.begin(); const body = new FormData(); body.append('photo', this.photo()!);
    this.http.put<{ version: string }>('/api/profile/me/photo', body, { headers: this.version(this.details()!.photoVersion) }).pipe(
      switchMap(result => { this.details.update(details => details ? { ...details, photoVersion: result.version } : null); return this.session.reload(); }),
      finalize(() => this.saving.set(false)),
    ).subscribe({ next: () => { this.saved.set(true); if (this.setup) void this.router.navigate(['/']); }, error: failure => this.fail(failure) });
  }
  protected logout(): void { this.session.logout().subscribe({ next: () => void this.router.navigate(['/sign-in']), error: failure => this.fail(failure) }); }
  private version(value: string): HttpHeaders { return new HttpHeaders({ 'If-Match': '"' + value + '"' }); }
  private begin(): void { this.error.set(''); this.saved.set(false); this.saving.set(true); }
  private fail(failure: unknown): void {
    const problem = toApiProblem(failure, 'Your profile could not be saved. Check your connection and try again.');
    this.error.set(problem.detail ?? problem.title);
    setTimeout(() => this.element.nativeElement.querySelector<HTMLElement>('[role=alert]')?.focus());
  }
}
