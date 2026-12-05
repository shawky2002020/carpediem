import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RegisterComponent } from './register.component';

describe('Leader registration', () => {
  afterEach(() => TestBed.resetTestingModule());
  it('requires personal details and a photo before submitting', () => {
    TestBed.configureTestingModule({ imports: [RegisterComponent], providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const fixture = TestBed.createComponent(RegisterComponent);
    fixture.detectChanges();
    const page: HTMLElement = fixture.nativeElement;
    expect(page.querySelector('input[type=file]')).not.toBeNull();
    expect(page.querySelector('#profile-fullName')).not.toBeNull();
    expect(page.querySelector<HTMLButtonElement>('button[type=submit]')!.disabled).toBe(true);
    page.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    TestBed.inject(HttpTestingController).expectNone('/api/accounts/register');
  });

  it('sends complete details, explicit education choices, and the image together as multipart', () => {
    TestBed.configureTestingModule({ imports: [RegisterComponent], providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const fixture = TestBed.createComponent(RegisterComponent);
    fixture.detectChanges();
    const page: HTMLElement = fixture.nativeElement;
    const values: Record<string, string> = { 'register-name': 'synthetic.leader', 'register-email': 'synthetic@example.invalid',
      'register-password': 'Synthetic123!', 'profile-fullName': 'Synthetic Leader', 'profile-phone': '+201000000000',
      'profile-location': 'Cairo', 'profile-skills': 'First aid', 'profile-languages': 'Arabic' };
    for (const [id, value] of Object.entries(values)) {
      const input = page.querySelector<HTMLInputElement>('#' + id)!;
      input.value = value; input.dispatchEvent(new Event('input'));
    }
    for (const box of page.querySelectorAll<HTMLInputElement>('input[type=checkbox]')) { box.checked = true; box.dispatchEvent(new Event('change')); }
    URL.createObjectURL = vi.fn(() => 'blob:synthetic'); URL.revokeObjectURL = vi.fn();
    const photo = new File(['synthetic'], 'synthetic.jpg', { type: 'image/jpeg' });
    const picker = page.querySelector<HTMLInputElement>('input[type=file]')!;
    Object.defineProperty(picker, 'files', { value: [photo] }); picker.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(page.querySelector<HTMLButtonElement>('button[type=submit]')!.disabled).toBe(false);
    page.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/session/antiforgery').flush({ requestToken: 'synthetic' });
    const request = http.expectOne('/api/accounts/register');
    expect(request.request.body).toBeInstanceOf(FormData);
    expect(request.request.body.get('fullName')).toBe('Synthetic Leader');
    expect(request.request.body.get('schoolNotApplicable')).toBe('true');
    expect(request.request.body.get('photo')).toBe(photo);
    request.flush({ message: 'Registration received.' }, { status: 202, statusText: 'Accepted' });
    fixture.detectChanges();
    expect(page.textContent).toContain('You can sign in after an Admin approves');
    http.verify();
  });
});
