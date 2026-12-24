import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { catchError, combineLatest, forkJoin, Observable, of, switchMap, tap } from 'rxjs';
import { Api, errorText } from '../core/api';
import { Auth } from '../core/auth';
import { Catalog, catalogs, Field } from '../core/catalog';
import {
  FuelGrade,
  GasStation,
  localInput,
  QualityCheck,
  Resource,
  resourcePaths,
  utcDate,
} from '../core/models';
import { checkRules, nonBlank } from '../core/validation';
import { Icon } from '../shared/icon';
@Component({
  selector: 'app-record',
  imports: [ReactiveFormsModule, RouterLink, Icon],
  templateUrl: './record.html',
})
export class RecordPage {
  private readonly api = inject(Api);
  readonly auth = inject(Auth);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  readonly catalog = signal<Catalog>(catalogs['quality-checks']);
  readonly mode = signal('new');
  readonly id = signal<number | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly error = signal('');
  readonly stations = signal<GasStation[]>([]);
  readonly fuels = signal<FuelGrade[]>([]);
  form = new FormGroup<Record<string, FormControl>>({});
  readonly maxDate = localInput(new Date());
  get basePath() {
    return resourcePaths[this.catalog().resource];
  }
  get heading() {
    return this.mode() === 'new'
      ? `Добавить: ${this.catalog().single.toLowerCase()}`
      : `${this.catalog().single} № ${this.id()}`;
  }
  constructor() {
    combineLatest([this.route.data, this.route.paramMap])
      .pipe(
        tap(([data, params]) => {
          this.catalog.set(catalogs[data['resource'] as Resource]);
          this.mode.set(data['mode']);
          this.id.set(params.has('id') ? Number(params.get('id')) : null);
          this.loading.set(true);
          this.error.set('');
          this.form = new FormGroup<Record<string, FormControl>>({});
        }),
        switchMap(() =>
          forkJoin({
            item: this.id() === null ? of(null) : this.api.get(this.catalog().resource, this.id()!),
            stations:
              this.catalog().resource === 'quality-checks'
                ? this.api.list('gas-stations')
                : of([] as GasStation[]),
            fuels:
              this.catalog().resource === 'quality-checks'
                ? this.api.list('fuel-grades')
                : of([] as FuelGrade[]),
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
          this.fuels.set(data.fuels);
          const values = (data.item ?? {}) as unknown as Record<string, unknown>;
          const controls: Record<string, FormControl> = {};
          for (const field of this.catalog().fields) {
            const rules: ValidatorFn[] = [];
            if (field.required) rules.push(Validators.required, nonBlank);
            if (field.max) rules.push(Validators.maxLength(field.max));
            if (field.key.endsWith('Id')) rules.push(Validators.min(1));
            let value: unknown = values[field.key] ?? '';
            if (field.key === 'checkedAt')
              value = data.item
                ? localInput(utcDate((data.item as QualityCheck).checkedAtUtc))
                : localInput(new Date());
            if (field.key === 'result' && !data.item) value = 'NotRecorded';
            controls[field.key] = new FormControl(value, rules);
          }
          this.form = new FormGroup(
            controls,
            this.catalog().resource === 'quality-checks' ? checkRules : null,
          );
        }
        this.loading.set(false);
      });
  }
  options(field: Field): { value: string | number; label: string }[] {
    if (field.key === 'gasStationId')
      return this.stations().map((item) => ({ value: item.id, label: item.name }));
    if (field.key === 'fuelGradeId')
      return this.fuels().map((item) => ({ value: item.id, label: item.name }));
    return field.options ?? [];
  }
  required(field: Field) {
    return (
      field.required || (field.key === 'comment' && this.form.get('result')?.value === 'Failed')
    );
  }
  fieldError(field: Field): string {
    const control = this.form.get(field.key);
    if (!control?.touched) return '';
    if (control.hasError('required') || control.hasError('min')) return 'Заполните поле.';
    if (control.hasError('maxlength')) return `Не более ${field.max} символов.`;
    if (field.key === 'checkedAt' && this.form.hasError('date'))
      return 'Укажите дату не позднее текущей.';
    if (field.key === 'comment' && this.form.hasError('comment'))
      return 'Укажите причину несоответствия.';
    return '';
  }
  display(field: Field): string {
    const value = this.form.get(field.key)?.value;
    if (field.type === 'select')
      return this.options(field).find((item) => item.value === value)?.label ?? '—';
    if (field.type === 'date') return new Date(value).toLocaleString('ru-RU');
    return value || '—';
  }
  save() {
    this.form.updateValueAndValidity();
    this.form.markAllAsTouched();
    if (this.form.invalid || this.saving()) return;
    this.saving.set(true);
    this.error.set('');
    const body = this.form.getRawValue();
    for (const key of Object.keys(body))
      if (typeof body[key] === 'string' && key !== 'checkedAt') body[key] = body[key].trim();
    if (body['checkedAt']) body['checkedAt'] = new Date(body['checkedAt']).toISOString();
    const request: Observable<unknown> =
      this.id() === null
        ? this.api.create(this.catalog().resource, body)
        : this.api.update(this.catalog().resource, this.id()!, body);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.saving.set(false);
        void this.router.navigate([this.basePath], { queryParamsHandling: 'preserve' });
      },
      error: (error) => {
        this.saving.set(false);
        this.error.set(errorText(error));
      },
    });
  }
}
