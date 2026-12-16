import { Component, input } from '@angular/core';
@Component({
  selector: 'app-icon',
  template: `<svg
    viewBox="0 0 24 24"
    fill="none"
    stroke="currentColor"
    stroke-width="1.7"
    stroke-linecap="round"
    stroke-linejoin="round"
    aria-hidden="true"
  >
    <path [attr.d]="paths[name()] || paths['plus']" />
  </svg>`,
  styles: `
    :host {
      display: inline-flex;
      width: 18px;
      height: 18px;
      flex-shrink: 0;
    }
    svg {
      width: 100%;
      height: 100%;
    }
  `,
})
export class Icon {
  readonly name = input('plus');
  readonly paths: Record<string, string> = {
    plus: 'M12 5v14M5 12h14',
    search: 'm21 21-4.5-4.5M19 11a8 8 0 1 1-16 0 8 8 0 0 1 16 0',
    table: 'M3 4h18v16H3zM3 10h18M3 15h18M9 4v16',
    cards: 'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z',
    edit: 'm15 5 4 4M4 20l5-1L21 7l-4-4L5 15z',
    trash: 'M3 6h18M9 6V3h6v3M5 6l1 15h12l1-15M10 10v7M14 10v7',
    arrow: 'm10 5-7 7 7 7M3 12h18',
    close: 'm6 6 12 12M6 18 18 6',
    open: 'm9 5 7 7-7 7',
    logout: 'M9 3H4v18h5M13 8l5 4-5 4M8 12h13',
  };
}
