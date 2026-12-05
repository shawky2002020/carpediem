import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { SessionService } from '../../core/auth/session.service';
import { ProfileEditorComponent } from './profile-editor.component';

describe('Photo recovery', () => {
  afterEach(() => TestBed.resetTestingModule());
  it('saves the versioned photo then refreshes the limited session before continuing', () => {
    const reload = vi.fn(() => of({ userId: 'synthetic', userName: 'synthetic', roles: ['Leader'], requiresPhotoSetup: false }));
    TestBed.configureTestingModule({ imports: [ProfileEditorComponent], providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(),
      { provide: ActivatedRoute, useValue: { snapshot: { routeConfig: { path: 'profile/setup' } } } },
      { provide: SessionService, useValue: { reload } }] });
    const router = TestBed.inject(Router); const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(ProfileEditorComponent);
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/profile/me/details').flush({ email: 'synthetic@example.invalid', photoVersion: '00000000-0000-0000-0000-000000000000' });
    fixture.detectChanges();
    const page: HTMLElement = fixture.nativeElement;
    expect(page.textContent).toContain('Add your profile photo');
    expect(page.querySelector('#profile-fullName')).toBeNull();
    URL.createObjectURL = vi.fn(() => 'blob:synthetic'); URL.revokeObjectURL = vi.fn();
    const picker = page.querySelector<HTMLInputElement>('input[type=file]')!;
    Object.defineProperty(picker, 'files', { value: [new File(['synthetic'], 'synthetic.jpg', { type: 'image/jpeg' })] });
    picker.dispatchEvent(new Event('change')); fixture.detectChanges();
    page.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    const upload = http.expectOne('/api/profile/me/photo');
    expect(upload.request.headers.get('If-Match')).toBe('"00000000-0000-0000-0000-000000000000"');
    expect(reload).not.toHaveBeenCalled();
    upload.flush({ version: 'new-version' });
    expect(reload).toHaveBeenCalledOnce(); expect(navigate).toHaveBeenCalledWith(['/']);
    http.verify();
  });
});
