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
import { Router, ActivatedRoute } from '@angular/router';
import { Assessment, AssessmentApi, AssessmentRequest, FuelRule } from '../core/assessment';
import { Auth } from '../core/auth';
import { runRequest } from '../core/api';
import { pairwiseWeights, saatyScale } from '../core/weights';
import { AssessmentResult } from '../shared/assessment-result';

@Component({
  selector: 'app-assessment',
  imports: [FormsModule, AssessmentResult],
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
  readonly weightsDialog = viewChild.required<ElementRef<HTMLDialogElement>>('weightsDialog');
  readonly mode = signal<'manual' | 'pairwise'>('manual');
  readonly draft = signal<Record<string, number>>({});
  readonly pairValues = signal<number[]>([]);
  readonly weightError = signal('');
  readonly scale = saatyScale;
  readonly pairs = computed(() => {
    const rows = this.profile()?.indicators ?? [];
    return rows.flatMap((left, i) => rows.slice(i + 1).map(right => ({ left, right })));
  });
  readonly comparison = computed(() => pairwiseWeights(this.profile()?.indicators.length ?? 6, this.pairValues()));
  lotNumber = '';
  supplier = '';
  comment = '';
  measurements: Record<string, number | null> = {};
  constructor() {
    this.load();
  }
  load() {
    runRequest(this.api.rules(), this.destroy, this.loading, this.error, rules => {
      this.rules.set(rules);
      this.selectFuel(rules[0]?.code ?? '');
      const copy = Number(this.route.snapshot.queryParamMap.get('copy'));
      if (copy > 0) this.copy(copy);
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

  openWeights() {
    this.mode.set('manual');
    this.draft.set({ ...this.weights() });
    this.pairValues.set(this.pairs().map(() => 1));
    this.weightError.set('');
    this.weightsDialog().nativeElement.showModal();
  }
  editWeight(code: string, value: number) {
    this.draft.update(w => ({ ...w, [code]: value }));
    this.weightError.set('');
  }
  editPair(index: number, value: number) {
    this.pairValues.update(values => values.map((v, i) => i === index ? Number(value) : v));
    this.weightError.set('');
  }
  standardWeights() {
    this.mode.set('manual');
    this.draft.set(Object.fromEntries(this.profile()!.indicators.map(i => [i.code, i.weight])));
    this.weightError.set('');
  }
  applyWeights() {
    const indicators = this.profile()!.indicators;
    let values = indicators.map(i => this.draft()[i.code]);
    if (this.mode() === 'pairwise') {
      const result = this.comparison();
      if (!result || result.cr > 0.10 + 1e-12) {
        this.weightError.set('Отношение согласованности выше 0,10. Пересмотрите оценки.');
        return;
      }
      values = result.weights.map(w => w * 100);
    }
    if (values.some(v => v === null || !Number.isFinite(v) || v < 0 || v > 100) ||
        values.reduce((sum, v) => sum + v, 0) <= 0) {
      this.weightError.set('Укажите веса от 0 до 100. Сумма должна быть больше нуля.');
      return;
    }
    this.weights.set(Object.fromEntries(indicators.map((i, index) => [i.code, values[index]])));
    this.changed();
    this.weightsDialog().nativeElement.close();
  }

  changed() {
    this.result.set(null);
    this.error.set('');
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
    if (form.invalid || !this.lotNumber.trim()) {
      form.control.markAllAsTouched();
      this.error.set('Укажите номер партии и проверьте измерения.');
      return;
    }
    this.result.set(null);
    runRequest(this.api.preview(this.body()), this.destroy, this.busy, this.error, r => {
      this.result.set(r);
      afterNextRender(() => {
        const panel = this.resultPanel()?.nativeElement;
        panel?.scrollIntoView({ block: 'start' });
        panel?.focus({ preventScroll: true });
      }, { injector: this.injector });
    });
  }
  save() {
    if (this.busy() || !this.result() || !this.auth.isAdmin()) return;
    runRequest(this.api.save(this.body()), this.destroy, this.busy, this.error, r => {
      void this.router.navigate(['/lots', r.id]);
    });
  }
  private copy(id: number) {
    runRequest(this.api.get(id), this.destroy, this.busy, this.error, r => {
      this.selectFuel(r.fuelCode);
      this.lotNumber = r.lotNumber;
      this.supplier = r.supplier ?? '';
      this.comment = r.comment ?? '';
      this.measurements = Object.fromEntries(r.indicators.map(i => [i.rule.code, i.value]));
      this.weights.set(Object.fromEntries(r.indicators.map(i => [i.rule.code, i.weight * 100])));
    });
  }
}
