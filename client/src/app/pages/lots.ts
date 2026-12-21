import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Assessment, AssessmentApi, assessmentLabels } from '../core/assessment';
import { errorText } from '../core/api';

@Component({
  selector: 'app-lots',
  imports: [RouterLink, FormsModule, DatePipe, DecimalPipe],
  template: `
    <div class="page-heading">
      <div>
        <p class="eyebrow">История расчётов</p>
        <h1>Архив партий</h1>
      </div>
      <a class="button primary" routerLink="/assessment">Новая проверка</a>
    </div>
    <section class="workspace">
      <div class="toolbar">
        <label class="search"
          ><span class="sr-only">Поиск партии</span
          ><input
            type="search"
            placeholder="Номер партии или поставщик"
            [ngModel]="search()"
            (ngModelChange)="search.set($event)"
        /></label>
        <select aria-label="Марка топлива" [ngModel]="fuel()" (ngModelChange)="fuel.set($event)">
          <option value="">Все марки</option>
          <option value="ai95">АИ-95-К5</option>
          <option value="diesel-winter">ДТ-З-К5</option>
        </select>
        <select
          aria-label="Статус партии"
          [ngModel]="status()"
          (ngModelChange)="status.set($event)"
        >
          <option value="">Все результаты</option>
          <option value="Passed">В пределах допуска</option>
          <option value="Failed">Есть нарушения</option>
          <option value="Incomplete">Недостаточно данных</option>
        </select>
        <select
          aria-label="Сортировка партий"
          [ngModel]="sort()"
          (ngModelChange)="sort.set($event)"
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
            (click)="view.set('table')"
          >
            Таблица</button
          ><button
            class="button compact"
            [class.selected]="view() === 'cards'"
            [attr.aria-pressed]="view() === 'cards'"
            (click)="view.set('cards')"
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
              [routerLink]="['/lots', r.id]"
              [attr.aria-label]="'Партия ' + r.lotNumber"
            >
              <div class="card-top">
                <h2>{{ r.lotNumber }}</h2>
                <span class="archive-score">{{
                  r.score === null ? '—' : (r.score | number: '1.2-3')
                }}</span>
              </div>
              <p>{{ r.fuelName }}</p>
              <p class="hint">{{ r.supplier || 'Поставщик не указан' }}</p>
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
                    <a class="lot-link" [routerLink]="['/lots', r.id]">{{ r.lotNumber }}</a><small
                      class="row-note"
                      >Проверка № {{ r.id }}</small
                    >
                  </td>
                  <td>
                    {{ r.fuelName }}<small class="row-note">{{ r.supplier }}</small>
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
                      [routerLink]="['/lots', r.id]"
                      [attr.aria-label]="'Открыть партию ' + r.lotNumber"
                      >Открыть →</a
                    >
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>
    <p class="hint archive-note">
      Всего проверок: {{ items().length }}. Повторные проверки хранятся отдельными записями.
    </p>
  `,
})
export class LotsPage {
  private readonly api = inject(AssessmentApi);
  private readonly destroy = inject(DestroyRef);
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
  constructor() {
    this.load();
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
