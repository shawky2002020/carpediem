import { Component, signal } from '@angular/core';
import { DraftEventFormComponent } from '../features/draft-events/components/draft-event-form.component';
import { AccountAccessComponent } from '../pages/account-access.component';
import { IconComponent } from '../shared/components/icon/icon.component';
import { LoadingPlaceholderComponent } from '../shared/components/loading-placeholder/loading-placeholder.component';
import { StateIllustrationComponent } from '../shared/components/state-illustration/state-illustration.component';
import { OperationalSpineComponent } from '../shared/components/operational-spine/operational-spine.component';

@Component({
  imports: [IconComponent, AccountAccessComponent, DraftEventFormComponent, OperationalSpineComponent, LoadingPlaceholderComponent, StateIllustrationComponent],
  templateUrl: './design-lab.component.html',
  styleUrl: './design-lab.component.scss',
})
export class DesignLabComponent {
  protected readonly working = signal(false);
  protected readonly intent = signal<'selection' | 'removal'>('selection');
  protected readonly outcome = signal('');
  protected readonly tones = ['neutral', 'info', 'success', 'warning', 'danger'];
}
