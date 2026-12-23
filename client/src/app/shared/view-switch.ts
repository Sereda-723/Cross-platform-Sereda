import { Component, input, output } from '@angular/core';
import { Icon } from './icon';

export type ViewMode = 'table' | 'cards';

@Component({
  selector: 'div[appViewSwitch]',
  imports: [Icon],
  template: `
    @for (option of options; track option.value) {
      <button type="button" [class]="textButtons() ? 'button compact' : 'icon-button'"
        [class.selected]="view() === option.value" [attr.aria-pressed]="view() === option.value"
        [attr.aria-label]="option.label" [attr.title]="titles() ? option.label : null"
        (click)="viewChange.emit(option.value)">
        @if (textButtons()) { {{ option.label }} } @else { <app-icon [name]="option.value" /> }
      </button>
    }
  `,
})
export class ViewSwitch {
  readonly view = input.required<ViewMode>();
  readonly viewChange = output<ViewMode>();
  readonly textButtons = input(false);
  readonly titles = input(false);
  readonly options = [
    { value: 'table', label: 'Таблица' },
    { value: 'cards', label: 'Карточки' },
  ] as const;
}
