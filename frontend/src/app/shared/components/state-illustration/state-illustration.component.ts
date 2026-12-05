import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-state-illustration',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true' },
  templateUrl: './state-illustration.component.html',
  styleUrl: './state-illustration.component.scss',
})
export class StateIllustrationComponent {
  readonly subject = input.required<'ledger' | 'invitation' | 'inbox'>();
}
