import { Component, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, of, startWith, Subject, switchMap, tap } from 'rxjs';
import { Assessment, AssessmentApi, FuelRule } from '../core/assessment';
import { errorText } from '../core/api';

@Component({
  selector: 'app-comparison',
  imports: [FormsModule, RouterLink, DecimalPipe],
  template: `
    <div class="page-heading">
      <div>
        <h1>Сравнение партий</h1>
      </div>
      <a class="button" routerLink="/assessment">Новый расчёт</a>
    </div>
    <section class="workspace">
      <div class="toolbar">
        <label class="inline-label"
          >Марка топлива<select
            aria-label="Марка топлива"
            [ngModel]="fuel"
            (ngModelChange)="fuel = $event; load()"
          >
            @for (r of rules(); track r.code) {
              <option [value]="r.code">{{ r.name }}</option>
            }
          </select></label
        >
      </div>
      @if (loading()) {
        <div class="empty" role="status">Загрузка…</div>
      } @else if (error()) {
        <div class="error-state" role="alert">
          {{ error() }}<button class="button" (click)="load()">Повторить</button>
        </div>
      } @else if (!items().length) {
        <div class="empty">Нет партий для сравнения.</div>
      } @else {
        <div class="ranking-list">
          @for (r of items(); track r.id; let n = $index) {
            <a class="ranking-row" [routerLink]="['/lots', r.id]"
              ><span class="rank-number">{{ n + 1 }}</span>
              <div>
                <strong>{{ r.lotNumber }}</strong><small class="row-note">{{ r.supplier }}</small>
              </div>
              <div class="ranking-track" aria-hidden="true">
                <span [style.width.%]="r.score! * 10"></span>
              </div>
              <strong class="ranking-score"
                >{{ r.score | number: '1.3-3' }}<small> / 10 →</small></strong
              ></a
            >
          }
        </div>
      }
    </section>
  `,
})
export class ComparisonPage {
  private readonly api = inject(AssessmentApi);
  private readonly refresh = new Subject<void>();
  readonly rules = signal<FuelRule[]>([]);
  readonly items = signal<Assessment[]>([]);
  readonly error = signal('');
  readonly loading = signal(true);
  fuel = 'ai95';
  constructor() {
    this.api
      .rules()
      .pipe(takeUntilDestroyed())
      .subscribe({ next: (r) => this.rules.set(r), error: (e) => this.error.set(errorText(e)) });
    this.refresh
      .pipe(
        startWith(undefined),
        tap(() => {
          this.loading.set(true);
          this.error.set('');
          this.items.set([]);
        }),
        switchMap(() =>
          this.api.compare(this.fuel, 'profile').pipe(
            catchError((e) => {
              this.error.set(errorText(e));
              return of([]);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((r) => {
        this.items.set(r);
        this.loading.set(false);
      });
  }
  load() {
    this.refresh.next();
  }
}
