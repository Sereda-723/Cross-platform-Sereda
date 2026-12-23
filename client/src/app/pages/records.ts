import {
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { catchError, combineLatest, forkJoin, of, startWith, Subject, switchMap, tap } from 'rxjs';
import { Api, errorText } from '../core/api';
import { Auth } from '../core/auth';
import { Catalog, catalogs } from '../core/catalog';
import {
  FuelGrade,
  GasStation,
  QualityCheck,
  Resource,
  resourcePaths,
  resultLabels,
  Row,
} from '../core/models';
import { ViewSwitch } from '../shared/view-switch';
import { DataView } from '../shared/data-view';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-records',
  imports: [FormsModule, RouterLink, DataView, Icon, ViewSwitch],
  templateUrl: './records.html',
})
export class Records {
  private readonly api = inject(Api);
  readonly auth = inject(Auth);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly reload = new Subject<void>();
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('deleteDialog');
  readonly catalog = signal<Catalog>(catalogs['quality-checks']);
  readonly basePath = computed(() => resourcePaths[this.catalog().resource]);
  readonly items = signal<Row[]>([]);
  readonly stations = signal<GasStation[]>([]);
  readonly fuels = signal<FuelGrade[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly message = signal('');
  readonly search = signal('');
  readonly filter = signal('');
  readonly station = signal('');
  readonly fuel = signal('');
  readonly view = signal<'table' | 'cards'>('table');
  readonly sort = signal('id');
  readonly direction = signal<'asc' | 'desc'>('desc');
  readonly pendingDelete = signal<Row | null>(null);
  readonly deleting = signal(false);
  readonly deleteError = signal('');
  readonly results = Object.entries(resultLabels);
  readonly cityOptions = computed(() =>
    [...new Set(this.items().map((row) => String(row['city'])))].sort(),
  );
  readonly filtered = computed(() => {
    const search = this.search().trim().toLocaleLowerCase('ru');
    const resource = this.catalog().resource;
    return this.items().filter((row) => {
      const matchesSearch = this.catalog().columns.some((column) => {
        const value =
          column.type === 'result'
            ? resultLabels[row[column.key] as keyof typeof resultLabels]
            : row[column.key];
        return String(value ?? '')
          .toLocaleLowerCase('ru')
          .includes(search);
      });
      const filterKey =
        resource === 'quality-checks' ? 'result' : resource === 'fuel-grades' ? 'fuelType' : 'city';
      return (
        matchesSearch &&
        (!this.filter() || row[filterKey] === this.filter()) &&
        (!this.station() || String(row['gasStationId']) === this.station()) &&
        (!this.fuel() || String(row['fuelGradeId']) === this.fuel())
      );
    });
  });
  constructor() {
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.search.set(params.get('q') ?? '');
      this.filter.set(params.get('filter') ?? '');
      this.station.set(params.get('station') ?? '');
      this.fuel.set(params.get('fuel') ?? '');
      this.view.set(params.get('view') === 'cards' ? 'cards' : 'table');
      this.sort.set(params.get('sort') ?? 'id');
      this.direction.set(params.get('dir') === 'asc' ? 'asc' : 'desc');
    });
    combineLatest([this.route.data, this.reload.pipe(startWith(undefined))])
      .pipe(
        tap(([data]) => {
          this.catalog.set(catalogs[data['resource'] as Resource]);
          this.loading.set(true);
          this.error.set('');
          this.items.set([]);
        }),
        switchMap(() =>
          forkJoin({
            items: this.api.list(this.catalog().resource),
            stations: this.api.list('gas-stations'),
            fuels: this.api.list('fuel-grades'),
          }).pipe(
            catchError((error) => {
              this.error.set(errorText(error));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((data) => {
        if (data) {
          this.stations.set(data.stations);
          const supportedFuels = data.fuels.filter((f) =>
            ['Бензин', 'Дизельное топливо'].includes(f.fuelType),
          );
          this.fuels.set(supportedFuels);
          this.items.set(
            data.items
              .filter(
                (item) =>
                  this.catalog().resource !== 'fuel-grades' ||
                  supportedFuels.some((f) => f.id === item.id),
              )
              .map((item) => {
                const check = item as QualityCheck;
                return {
                  ...item,
                  station: data.stations.find((s) => s.id === check.gasStationId)?.name ?? '',
                  fuel: data.fuels.find((f) => f.id === check.fuelGradeId)?.name ?? '',
                };
              }),
          );
        }
        this.loading.set(false);
      });
  }
  query(key: string, value: string) {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { [key]: value || null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
  changeSort(sort: { key: string; direction: 'asc' | 'desc' }) {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { sort: sort.key, dir: sort.direction },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
  retry() {
    this.reload.next();
  }
  askDelete(row: Row) {
    this.pendingDelete.set(row);
    this.deleteError.set('');
    this.dialog().nativeElement.showModal();
  }
  cancelDelete() {
    if (!this.deleting()) this.dialog().nativeElement.close();
  }
  confirmDelete() {
    const row = this.pendingDelete();
    if (!row || this.deleting()) return;
    this.deleting.set(true);
    this.api
      .remove(this.catalog().resource, row.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.deleting.set(false);
          this.dialog().nativeElement.close();
          this.pendingDelete.set(null);
          this.message.set('Запись удалена.');
          this.reload.next();
        },
        error: (error) => {
          this.deleting.set(false);
          this.deleteError.set(errorText(error));
        },
      });
  }
}
