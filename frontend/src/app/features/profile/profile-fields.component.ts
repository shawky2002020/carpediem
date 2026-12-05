import { Component, input } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';

export function profileControls() {
  const required = (max: number) => new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(max), Validators.pattern(/\S/)] });
  return { fullName: required(200), phone: required(40), location: required(200), skills: required(1000), languages: required(500),
    school: new FormControl('', { nonNullable: true, validators: Validators.maxLength(200) }), schoolNotApplicable: new FormControl(false, { nonNullable: true }),
    university: new FormControl('', { nonNullable: true, validators: Validators.maxLength(200) }), universityNotApplicable: new FormControl(false, { nonNullable: true }) };
}

export function educationComplete(form: FormGroup): boolean {
  return ['school', 'university'].every(key => form.get(key + 'NotApplicable')?.value || String(form.get(key)?.value ?? '').trim().length > 0);
}

@Component({
  selector: 'app-profile-fields',
  imports: [ReactiveFormsModule],
  template: `
    <div [formGroup]="form()" class="profile-fields">
      <fieldset><legend>About you</legend><p class="section-hint">Help your team get to know you and stay in touch.</p>
        @for (field of fields; track field.key) {
          <div class="field">
            <label [for]="'profile-' + field.key">{{ field.label }}</label>
            <input [id]="'profile-' + field.key" [formControlName]="field.key" [type]="field.key === 'phone' ? 'tel' : 'text'"
              [attr.autocomplete]="field.autocomplete" [maxlength]="field.max" required
              [attr.aria-invalid]="form().get(field.key)?.touched && form().get(field.key)?.invalid || null"
              [attr.aria-describedby]="'profile-' + field.key + '-hint'">
            <p class="hint" [id]="'profile-' + field.key + '-hint'">
              @if (form().get(field.key)?.touched && form().get(field.key)?.invalid) { <span class="field-error">Enter {{ field.label.toLowerCase() }}.</span> }
              @else { {{ field.hint }} }
            </p>
          </div>
        }
      </fieldset>
      <fieldset><legend>Education</legend><p class="section-hint">Choose “Not applicable” for education that does not apply to you.</p>
        @for (key of education; track key) {
          <div class="field">
            <label [for]="'profile-' + key">{{ key === 'school' ? 'School' : 'University' }}</label>
            <input [id]="'profile-' + key" [formControlName]="key" maxlength="200"
              [attr.required]="!form().get(key + 'NotApplicable')?.value || null" [readOnly]="form().get(key + 'NotApplicable')?.value"
              [attr.aria-describedby]="'profile-' + key + '-hint'">
            <label class="checkbox"><input type="checkbox" [formControlName]="key + 'NotApplicable'" (change)="clearEducation(key)"> Not applicable</label>
            @if (form().get(key)?.touched && !form().get(key + 'NotApplicable')?.value && !form().get(key)?.value?.trim()) {
              <p class="field-error" [id]="'profile-' + key + '-hint'">Enter your {{ key }} or choose Not applicable.</p>
            }
          </div>
        }
      </fieldset>
    </div>
  `,
  styleUrl: './profile-form.scss',
})
export class ProfileFieldsComponent {
  readonly form = input.required<FormGroup>();
  protected readonly education = ['school', 'university'];
  protected readonly fields = [
    { key: 'fullName', label: 'Full name', max: 200, autocomplete: 'name', hint: 'Use the name your team knows you by.' },
    { key: 'phone', label: 'Phone number', max: 40, autocomplete: 'tel', hint: 'Include your country code.' },
    { key: 'location', label: 'Location', max: 200, autocomplete: 'address-level2', hint: 'Your city or area.' },
    { key: 'skills', label: 'Skills or tags', max: 1000, autocomplete: 'off', hint: 'For example: first aid, photography, organizing.' },
    { key: 'languages', label: 'Languages', max: 500, autocomplete: 'off', hint: 'For example: Arabic, English.' },
  ];
  protected clearEducation(key: string): void { if (this.form().get(key + 'NotApplicable')?.value) this.form().get(key)?.setValue(''); }
}
