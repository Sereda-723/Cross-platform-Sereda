import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Assessment, AssessmentApi, assessmentLabels } from '../core/assessment';
import { errorText } from '../core/api';

@Component({
  selector: 'app-lots',
  imports: [RouterLink, FormsModule, DatePipe, DecimalPipe],
  template: `
    <div class="page-heading">
      <div>
        <h1>Архив партий</h1>
      </div>
      <div class="export-actions"><button class="button" (click)="exportCsv()" [disabled]="!filtered().length">Выгрузить CSV</button><a class="button primary" routerLink="/assessment">Новая проверка</a></div>
    </div>
    <section class="workspace">
      <div class="toolbar">
        <label class="search"
          ><span class="sr-only">Поиск партии</span
          ><input
            type="search"
            placeholder="Номер партии или поставщик"
            [ngModel]="search()"
            (ngModelChange)="query('q', $event)"
        /></label>
        <select aria-label="Марка топлива" [ngModel]="fuel()" (ngModelChange)="query('fuel', $event)">
          <option value="">Все марки</option>
          <option value="ai95">АИ-95-К5</option>
          <option value="diesel-winter">ДТ-З-К5</option>
        </select>
        <select
          aria-label="Статус партии"
          [ngModel]="status()"
          (ngModelChange)="query('status', $event)"
        >
          <option value="">Все результаты</option>
          <option value="Passed">В пределах допуска</option>
          <option value="Failed">Есть нарушения</option>
          <option value="Incomplete">Недостаточно данных</option>
        </select>
        <select
          aria-label="Сортировка партий"
          [ngModel]="sort()"
          (ngModelChange)="query('sort', $event)"
        >
          <option value="date">Сначала новые</option>
          <option value="score">По оценке</option>
          <option value="lot">По номеру партии</option>
        </select>
        <div class="view-switch" role="group" aria-label="Вид архива">
          <button
            class="button compact"
            [class.selected]="view() === 'table'"
            [attr.aria-pressed]="view() === 'table'"
            (click)="query('view', 'table')"
          >
            Таблица</button
          ><button
            class="button compact"
            [class.selected]="view() === 'cards'"
            [attr.aria-pressed]="view() === 'cards'"
            (click)="query('view', 'cards')"
          >
            Карточки
          </button>
        </div>
      </div>
      @if (loading()) {
        <div class="empty" role="status">Загрузка архива…</div>
      } @else if (error()) {
        <div class="error-state" role="alert">
          {{ error() }}<button class="button" (click)="load()">Повторить</button>
        </div>
      } @else if (!filtered().length) {
        <div class="empty">Партий не найдено. Измените фильтры или сохраните новый расчёт.</div>
      } @else if (view() === 'cards') {
        <div class="card-grid">
          @for (r of filtered(); track r.id) {
            <a
              class="record-card lot-card"
              [routerLink]="['/lots', r.id]" queryParamsHandling="preserve"
              [attr.aria-label]="'Партия ' + r.lotNumber"
            >
              <div class="card-top">
                <h2>{{ r.lotNumber }}</h2>
                <span class="archive-score">{{
                  r.score === null ? '—' : (r.score | number: '1.2-3')
                }}</span>
              </div>
              <p>{{ r.fuelName }}</p>
              @if (r.supplier) { <p class="hint">{{ r.supplier }}</p> }
              <span [class]="'badge ' + r.status">{{ labels[r.status] }}</span>
              <p class="hint">{{ r.createdAtUtc | date: 'dd.MM.yyyy HH:mm' }}</p>
            </a>
          }
        </div>
      } @else {
        <div class="table-scroll">
          <table>
            <caption class="sr-only">
              Сохранённые расчёты партий
            </caption>
            <thead>
              <tr>
                <th>Партия</th>
                <th>Марка / поставщик</th>
                <th>Дата</th>
                <th>Оценка</th>
                <th>Результат</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (r of filtered(); track r.id) {
                <tr>
                  <td>
                    <a class="lot-link" [routerLink]="['/lots', r.id]" queryParamsHandling="preserve">{{ r.lotNumber }}</a><small
                      class="row-note"
                      >Проверка № {{ r.id }}</small
                    >
                  </td>
                  <td>
                    {{ r.fuelName }} @if (r.supplier) { <small class="row-note">{{ r.supplier }}</small> }
                  </td>
                  <td>{{ r.createdAtUtc | date: 'dd.MM.yyyy HH:mm' }}</td>
                  <td class="archive-score">
                    {{ r.score === null ? '—' : (r.score | number: '1.2-3') }}
                  </td>
                  <td>
                    <span [class]="'badge ' + r.status">{{ labels[r.status] }}</span>
                  </td>
                  <td>
                    <a
                      class="button compact"
                      [routerLink]="['/lots', r.id]" queryParamsHandling="preserve"
                      [attr.aria-label]="'Открыть партию ' + r.lotNumber"
                      >Открыть</a
                    >
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>
  `,
})
export class LotsPage {
  private readonly api = inject(AssessmentApi);
  private readonly destroy = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  readonly labels = assessmentLabels;
  readonly items = signal<Assessment[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly search = signal('');
  readonly fuel = signal('');
  readonly status = signal('');
  readonly sort = signal('date');
  readonly view = signal('table');
  readonly filtered = computed(() => {
    const query = this.search().trim().toLocaleLowerCase('ru');
    return this.items()
      .filter(
        (r) =>
          (!this.fuel() || r.fuelCode === this.fuel()) &&
          (!this.status() || r.status === this.status()) &&
          `${r.lotNumber} ${r.supplier ?? ''}`.toLocaleLowerCase('ru').includes(query),
      )
      .sort((a, b) =>
        this.sort() === 'score'
          ? (b.score ?? -1) - (a.score ?? -1)
          : this.sort() === 'lot'
            ? a.lotNumber.localeCompare(b.lotNumber, 'ru')
            : b.id! - a.id!,
      );
  });
  exportCsv() {
    const cell = (value: unknown) => {
      let text = String(value ?? '');
      if (/^\s*[=+\-@]/.test(text) || /^[\t\r\n]/.test(text)) text = "'" + text;
      return '"' + text.replaceAll('"', '""') + '"';
    };
    const rows = [['Партия', 'Марка', 'Поставщик', 'Дата', 'Оценка', 'Результат'], ...this.filtered().map(r => [r.lotNumber, r.fuelName, r.supplier, r.createdAtUtc, r.score === null ? '' : String(r.score).replace('.', ','), this.labels[r.status]])];
    const url = URL.createObjectURL(new Blob(['\uFEFF' + rows.map(row => row.map(cell).join(';')).join('\r\n')], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'fuel-archive.csv';
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }
  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe(params => {
      this.search.set(params.get('q') ?? '');
      this.fuel.set(params.get('fuel') ?? '');
      this.status.set(params.get('status') ?? '');
      this.sort.set(params.get('sort') ?? 'date');
      this.view.set(params.get('view') === 'cards' ? 'cards' : 'table');
    });
    this.load();
  }
  query(key: string, value: string) {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { [key]: value || null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
  load() {
    this.loading.set(true);
    this.error.set('');
    this.api
      .list()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (rows) => {
          this.items.set(rows);
          this.loading.set(false);
        },
        error: (e) => {
          this.error.set(errorText(e));
          this.loading.set(false);
        },
      });
  }
}
