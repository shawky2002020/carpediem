import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-loading-placeholder',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true', '[class.record]': 'layout() === "record"' },
  template: `
    @if (layout() === 'record') {
      <div class="record-context"><span></span><span></span></div>
      <div class="record-actions"><span></span><span></span></div>
    } @else {
      @for (row of rows; track row) {
        <div class="row">
          <span class="marker"></span>
          <div class="lines"><span></span><span></span></div>
        </div>
      }
    }
  `,
  styleUrl: './loading-placeholder.component.scss',
})
export class LoadingPlaceholderComponent {
  readonly layout = input<'list' | 'record'>('list');
  protected readonly rows = [1, 2, 3];
}
