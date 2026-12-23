import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, forkJoin, Observable, of, Subject, switchMap, tap } from 'rxjs';
import { Api, errorText } from '../core/api';
import { catalogs } from '../core/catalog';
import { CheckReport, Column, FuelGrade, GasStation, Row, StationSummary } from '../core/models';
import { DataView } from '../shared/data-view';
import { ViewSwitch } from '../shared/view-switch';
@Component({
  selector: 'app-reports',
  imports: [FormsModule, DataView, ViewSwitch],
  templateUrl: './reports.html',
})
export class Reports {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly reload = new Subject<void>();
  readonly report = signal('summary');
  readonly selected = signal('');
  readonly stations = signal<GasStation[]>([]);
  readonly fuels = signal<FuelGrade[]>([]);
  readonly rows = signal<Row[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly view = signal<'table' | 'cards'>('table');
  readonly sort = signal('id');
  readonly direction = signal<'asc' | 'desc'>('asc');
  readonly columns = computed<Column[]>(() =>
    this.report() === 'summary'
      ? [
          { key: 'name', label: 'АЗС' },
          { key: 'city', label: 'Город' },
          { key: 'total', label: 'Всего' },
          { key: 'passed', label: 'Соответствует' },
          { key: 'failed', label: 'Не соответствует' },
          { key: 'notRecorded', label: 'Не указан' },
        ]
      : catalogs['quality-checks'].columns,
  );
  constructor() {
    this.reload
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set('');
          this.rows.set([]);
        }),
        switchMap(() => {
          const report = this.report();
          const id = Number(this.selected());
          const request: Observable<(CheckReport | StationSummary)[]> =
            report === 'summary'
              ? this.api.stationSummary()
              : report === 'failed'
                ? this.api.failedChecks()
                : id > 0
                  ? report === 'station'
                    ? this.api.stationChecks(id)
                    : this.api.fuelChecks(id)
                  : of([]);
          return forkJoin({
            rows: request,
            stations: this.api.list('gas-stations'),
            fuels: this.api.list('fuel-grades'),
          }).pipe(
            catchError((error) => {
              this.error.set(errorText(error));
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((data) => {
        if (data) {
          this.rows.set(data.rows.map((row) => ({ ...row }) as Row));
          this.stations.set(data.stations);
          this.fuels.set(data.fuels);
        }
        this.loading.set(false);
      });
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      const report = params.get('report') ?? 'summary';
      this.report.set(
        ['summary', 'failed', 'station', 'fuel'].includes(report) ? report : 'summary',
      );
      this.selected.set(params.get('id') ?? '');
      this.view.set(params.get('view') === 'cards' ? 'cards' : 'table');
      this.sort.set(params.get('sort') ?? 'id');
      this.direction.set(params.get('dir') === 'desc' ? 'desc' : 'asc');
      this.reload.next();
    });
  }
  query(values: Record<string, string | null>) {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: values,
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
  changeReport(value: string) {
    this.query({ report: value, id: null, sort: null, dir: null });
  }
  changeSort(sort: { key: string; direction: 'asc' | 'desc' }) {
    this.query({ sort: sort.key, dir: sort.direction });
  }
  retry() {
    this.reload.next();
  }
}
