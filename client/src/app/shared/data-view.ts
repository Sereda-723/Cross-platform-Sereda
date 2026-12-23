import { Component, computed, input, output } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Column, Result, resultLabels, Row, utcDate } from '../core/models';
import { Icon } from './icon';
@Component({
  selector: 'app-data-view',
  imports: [RouterLink, Icon, NgTemplateOutlet],
  templateUrl: './data-view.html',
})
export class DataView {
  readonly rows = input<Row[]>([]);
  readonly columns = input<Column[]>([]);
  readonly view = input<'table' | 'cards'>('table');
  readonly basePath = input('');
  readonly canEdit = input(false);
  readonly sort = input('id');
  readonly direction = input<'asc' | 'desc'>('desc');
  readonly sortChanged = output<{ key: string; direction: 'asc' | 'desc' }>();
  readonly remove = output<Row>();
  readonly ordered = computed(() => {
    const factor = this.direction() === 'asc' ? 1 : -1;
    return [...this.rows()].sort((a, b) => {
      const av = a[this.sort()],
        bv = b[this.sort()];
      return (
        factor *
        (typeof av === 'number' && typeof bv === 'number'
          ? av - bv
          : String(av ?? '').localeCompare(String(bv ?? ''), 'ru', { numeric: true }))
      );
    });
  });
  changeSort(key: string) {
    this.sortChanged.emit({
      key,
      direction: this.sort() === key && this.direction() === 'asc' ? 'desc' : 'asc',
    });
  }
  text(row: Row, column: Column): string {
    const value = row[column.key];
    if (value === null || value === undefined || value === '') return '—';
    if (column.type === 'result') return resultLabels[value as Result] ?? String(value);
    if (column.type === 'date')
      return utcDate(String(value)).toLocaleString('ru-RU', {
        dateStyle: 'short',
        timeStyle: 'short',
      });
    return String(value);
  }
}
