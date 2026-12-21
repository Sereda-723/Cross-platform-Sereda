import {
  Component,
  DestroyRef,
  inject,
  signal,
  computed,
  afterNextRender,
  ElementRef,
  Injector,
  viewChild,
} from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink, ActivatedRoute } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Assessment, AssessmentApi, AssessmentRequest, FuelRule } from '../core/assessment';
import { Auth } from '../core/auth';
import { errorText } from '../core/api';
import { AssessmentResult } from '../shared/assessment-result';

@Component({
  selector: 'app-assessment',
  imports: [FormsModule, RouterLink, AssessmentResult],
  templateUrl: './assessment.html',
})
export class AssessmentPage {
  private readonly api = inject(AssessmentApi);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroy = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly resultPanel = viewChild<ElementRef<HTMLElement>>('resultPanel');
  readonly auth = inject(Auth);
  readonly rules = signal<FuelRule[]>([]);
  readonly profile = signal<FuelRule | null>(null);
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly result = signal<Assessment | null>(null);
  readonly weights = signal<Record<string, number>>({});
  readonly weightTotal = computed(() =>
    Object.values(this.weights()).reduce((a, b) => a + (b ?? 0), 0),
  );
  lotNumber = '';
  supplier = '';
  comment = '';
  measurements: Record<string, number | null> = {};
  constructor() {
    this.load();
  }
  load() {
    this.loading.set(true);
    this.error.set('');
    this.api
      .rules()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (rules) => {
          this.rules.set(rules);
          this.selectFuel(rules[0]?.code ?? '');
          this.loading.set(false);
          const copy = Number(this.route.snapshot.queryParamMap.get('copy'));
          if (copy > 0) this.copy(copy);
        },
        error: (e) => {
          this.loading.set(false);
          this.error.set(errorText(e));
        },
      });
  }
  selectFuel(code: string) {
    const rule = this.rules().find((r) => r.code === code) ?? null;
    this.profile.set(rule);
    this.measurements = Object.fromEntries(rule?.indicators.map((i) => [i.code, null]) ?? []);
    this.resetWeights();
    this.changed();
  }
  resetWeights() {
    this.weights.set(
      Object.fromEntries(this.profile()?.indicators.map((i) => [i.code, i.weight]) ?? []),
    );
    this.changed();
  }
  weight(code: string, value: number) {
    this.weights.update((w) => ({ ...w, [code]: value }));
    this.changed();
  }
  changed() {
    this.result.set(null);
    this.error.set('');
  }
  example(kind: 'good' | 'failed' | 'missing') {
    this.selectFuel(kind === 'missing' ? 'diesel-winter' : 'ai95');
    this.lotNumber = kind === 'good' ? 'B-104' : kind === 'failed' ? 'B-105' : 'D-206';
    this.supplier = 'Учебный пример';
    this.comment = '';
    this.measurements =
      kind === 'missing'
        ? { CN: 55, FLASH: 70, S: 1.9, WATER: 50, WEAR: 300, CFPP: null }
        : {
            RON: 97,
            MON: 87,
            S: kind === 'failed' ? 12 : 1.9,
            BENZENE: 0.2,
            RESIN: 1.4,
            INDUCTION: 600,
          };
  }
  private body(): AssessmentRequest {
    return {
      fuelCode: this.profile()!.code,
      lotNumber: this.lotNumber.trim(),
      supplier: this.supplier,
      comment: this.comment,
      measurements: { ...this.measurements },
      weights: { ...this.weights() },
    };
  }
  calculate(form: NgForm) {
    if (this.busy()) return;
    if (
      form.invalid ||
      !this.lotNumber.trim() ||
      Object.values(this.weights()).some(
        (w) => w === null || !Number.isFinite(w) || w < 0 || w > 100,
      ) ||
      this.weightTotal() <= 0
    ) {
      form.control.markAllAsTouched();
      this.error.set('Укажите номер партии, проверьте диапазоны измерений и веса.');
      return;
    }
    this.busy.set(true);
    this.error.set('');
    this.result.set(null);
    this.api
      .preview(this.body())
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (r) => {
          this.result.set(r);
          this.busy.set(false);
          afterNextRender(
            () => {
              const panel = this.resultPanel()?.nativeElement;
              panel?.scrollIntoView({ block: 'start' });
              panel?.focus({ preventScroll: true });
            },
            { injector: this.injector },
          );
        },
        error: (e) => {
          this.error.set(errorText(e));
          this.busy.set(false);
        },
      });
  }
  save() {
    if (this.busy() || !this.result() || !this.auth.isAdmin()) return;
    this.busy.set(true);
    this.error.set('');
    this.api
      .save(this.body())
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (r) => {
          this.busy.set(false);
          void this.router.navigate(['/lots', r.id]);
        },
        error: (e) => {
          this.error.set(errorText(e));
          this.busy.set(false);
        },
      });
  }
  private copy(id: number) {
    this.busy.set(true);
    this.api
      .get(id)
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (r) => {
          this.selectFuel(r.fuelCode);
          this.lotNumber = r.lotNumber;
          this.supplier = r.supplier ?? '';
          this.comment = r.comment ?? '';
          this.measurements = Object.fromEntries(r.indicators.map((i) => [i.rule.code, i.value]));
          this.weights.set(
            Object.fromEntries(r.indicators.map((i) => [i.rule.code, i.weight * 100])),
          );
          this.busy.set(false);
        },
        error: (e) => {
          this.error.set(errorText(e));
          this.busy.set(false);
        },
      });
  }
}
