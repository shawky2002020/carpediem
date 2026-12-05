import { Component, OnDestroy, output, signal } from '@angular/core';

@Component({
  selector: 'app-profile-photo-picker',
  template: `
    <div class="photo-picker">
      <div class="photo-preview">
        @if (preview()) { <img [src]="preview()" width="96" height="96" alt="Selected profile photo preview"> }
        @else { <span aria-hidden="true">+</span> }
      </div>
      <div class="field"><label for="profile-photo">Profile photo</label>
        <input id="profile-photo" type="file" accept="image/jpeg,image/png,image/webp" (change)="choose($event)" aria-describedby="photo-hint photo-selection" [attr.aria-invalid]="error() ? true : null">
        <p id="photo-hint" class="hint">JPEG, PNG, or WebP. Up to 3 MB and 16 million pixels.</p>
        <p id="photo-selection" class="hint" aria-live="polite">{{ error() || selection() }}</p>
      </div>
    </div>
  `,
  styleUrl: './profile-form.scss',
})
export class ProfilePhotoPickerComponent implements OnDestroy {
  readonly photoChange = output<File | null>();
  protected readonly preview = signal('');
  protected readonly selection = signal('No photo selected.');
  protected readonly error = signal('');
  protected choose(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    this.release(); this.error.set(''); this.photoChange.emit(null);
    if (!file) { this.selection.set('No photo selected.'); return; }
    if (file.size > 3 * 1024 * 1024 || !['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
      this.error.set('Choose a JPEG, PNG, or WebP photo up to 3 MB.'); return;
    }
    this.preview.set(URL.createObjectURL(file)); this.selection.set(file.name); this.photoChange.emit(file);
  }
  private release(): void { if (this.preview()) URL.revokeObjectURL(this.preview()); this.preview.set(''); }
  ngOnDestroy(): void { this.release(); }
}
