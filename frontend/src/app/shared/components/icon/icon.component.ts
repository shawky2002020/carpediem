import { ChangeDetectionStrategy, Component, input } from '@angular/core';

const paths = {
  home: 'm3 11 9-7 9 7 M6 10v10h12V10 M10 20v-6h4v6',
  dashboard: 'M4 5h16v15H4z M4 9h16 M8 3v4 M16 3v4 M8 13h3 M14 13h2 M8 16h3',
  drafts: 'M6 3h9l4 4v14H6z M14 3v5h5 M9 12h7 M9 16h5',
  accounts: 'M14 19H3v-2a5.5 5.5 0 0 1 11 0z M8.5 10a3 3 0 1 0 0-6 3 3 0 0 0 0 6 M16 5a3 3 0 0 1 0 6 M17 13a5 5 0 0 1 4 5v1h-4',
  search: 'M10.5 17a6.5 6.5 0 1 0 0-13 6.5 6.5 0 0 0 0 13z M15.2 15.2 20 20',
  filters: 'M4 7h5 M13 7h7 M9 5v4 M4 12h10 M18 12h2 M14 10v4 M4 17h3 M11 17h9 M7 15v4',
  close: 'm6 6 12 12 M18 6 6 18',
  chevron: 'm9 5 7 7-7 7',
  back: 'M20 12H4m7-7-7 7 7 7',
  feedback: 'M4 4h16v12h-8l-6 4v-4H4z M8 8h8 M8 12h5',
  incidents: 'm12 3 9 16H3z M12 9v4 M12 15v1',
  appointments: 'M4 5h16v15H4z M4 9h16 M8 3v4 M16 3v4 m-7 7 2 2 4-4',
  profile: 'M12 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7 M5 21v-2a7 6 0 0 1 14 0v2',
  inbox: 'M5 18h14l-2-3V9a5 5 0 0 0-10 0v6z M10 20a2.3 2.3 0 0 0 4 0',
  exit: 'M10 4H4v16h6 M9 12h12 M17 8l4 4-4 4',
  menu: 'M4 6h16M4 12h16M4 18h16',
  location: 'M19 10c0 4.6-7 10-7 10s-7-5.4-7-10a7 7 0 1 1 14 0Z M14.3 10a2.3 2.3 0 1 1-4.6 0 2.3 2.3 0 0 1 4.6 0Z',
  check: 'm5 12 4 4L19 6',
  minus: 'M5 12h14',
  enter: 'M15 5h5v14h-5 M4 12h12m-5-4 4 4-4 4',
  add: 'M12 5v14M5 12h14',
  addPerson: 'M12 10a3.5 3.5 0 1 0-7 0 3.5 3.5 0 0 0 7 0Z M2.5 20v-1a6 6 0 0 1 11-3.3 M18 9v8m-4-4h8',
  save: 'M4 4h13l3 3v13H4z M8 4v5h7V4 M8 20v-7h8v7',
  edit: 'm5 15-1 5 5-1L20 8l-4-4Zm9-9 4 4',
  refresh: 'M20 11a8 8 0 1 0-2.1 6.4M20 5v6h-6',
  attendance: 'M9 5H5v15h14V5h-4 M9 3h6v4H9z M8.5 13l2 2 4.5-4',
  history: 'M4 11a8 8 0 1 1 1.9 6M4 5v6h6 M12 8v4l3 2',
  send: 'm3 4 18 8-18 8 3-8-3-8Zm3 8h15',
  clock: 'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0ZM12 7v5l3 2',
  eye: 'M2.5 12s3.5-6 9.5-6 9.5 6 9.5 6-3.5 6-9.5 6-9.5-6-9.5-6Zm12.5 0a3 3 0 1 1-6 0 3 3 0 0 1 6 0Z',
  eyeOff: 'm3 3 18 18 M10.5 6.1 12 6c6 0 9.5 6 9.5 6a17 17 0 0 1-3 3.3M14.5 17.6c-.8.3-1.6.4-2.5.4-6 0-9.5-6-9.5-6A18 18 0 0 1 6 8.3',
};

@Component({
  selector: 'app-icon',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    'aria-hidden': 'true',
    '[attr.data-size]': 'size()',
    '[class.directional]': 'name() === "back" || name() === "chevron"',
  },
  template: `
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.65"
      stroke-linejoin="round" stroke-linecap="round" focusable="false">
      <path [attr.d]="paths[name()]" />
    </svg>
  `,
  styles: `
    :host { display: inline-flex; inline-size: var(--icon-size); block-size: var(--icon-size); flex: none; }
    :host([data-size='xs']) { --icon-size: var(--cd-icon-size-xs); }
    :host([data-size='sm']) { --icon-size: var(--cd-icon-size-sm); }
    :host([data-size='md']) { --icon-size: var(--cd-icon-size-md); }
    :host(.directional:dir(rtl)) svg { scale: -1 1; }
    svg { inline-size: 100%; block-size: 100%; }
  `,
})
export class IconComponent {
  readonly name = input.required<keyof typeof paths>();
  readonly size = input<'xs' | 'sm' | 'md'>('sm');
  protected readonly paths = paths;
}
