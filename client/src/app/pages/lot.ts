import { Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, of, switchMap, tap } from 'rxjs';
import { Assessment, AssessmentApi, downloadReport } from '../core/assessment';
import { Auth } from '../core/auth';
import { errorText } from '../core/api';
import { AssessmentResult } from '../shared/assessment-result';

@Component({
  selector: 'app-lot',
  imports: [RouterLink, DatePipe, AssessmentResult],
  template: `
    <a class="back-link" routerLink="/lots">← Архив партий</a>
    @if (loading()) {
      <div class="empty" role="status">Загрузка проверки…</div>
    }
    @if (error()) {
      <p class="error-message" role="alert">{{ error() }}</p>
    }
    @if (item(); as r) {
      <div class="page-heading">
        <div>
          <p class="eyebrow">{{ r.fuelName }} · Проверка № {{ r.id }}</p>
          <h1>Партия {{ r.lotNumber }}</h1>
          <p class="hint">{{ r.supplier }} · {{ r.createdAtUtc | date: 'dd.MM.yyyy HH:mm' }}</p>
        </div>
        <div class="export-actions">
          <button class="button" (click)="export('xml')" [disabled]="busy()">Экспорт XML</button
          ><button class="button" (click)="export('csv')" [disabled]="busy()">Таблица CSV</button>
        </div>
      </div>
      <section class="workspace">
        <app-assessment-result [result]="r" />
        @if (r.comment) {
          <p class="lot-comment">{{ r.comment }}</p>
        }
        <div class="result-actions">
          <a class="button" routerLink="/assessment" [queryParams]="{ copy: r.id }"
            >Повторная проверка</a
          >
          @if (auth.isAdmin()) {
            <button class="button delete-link" (click)="askDelete()" [disabled]="busy()">
              Удалить проверку
            </button>
          }
        </div>
      </section>
    }
    <dialog
      #deleteDialog
      aria-labelledby="assessment-delete-title"
      (cancel)="busy() ? $event.preventDefault() : null"
    >
      <h2 id="assessment-delete-title">Удалить проверку?</h2>
      <p class="hint">
        Проверка № {{ item()?.id }} партии {{ item()?.lotNumber }} будет удалена из архива.
      </p>
      @if (deleteError()) {
        <p role="alert" class="error-message">{{ deleteError() }}</p>
      }
      <div class="form-actions">
        <button class="button" autofocus (click)="cancelDelete()" [disabled]="busy()">Отмена</button
        ><button class="button destructive" (click)="remove()" [disabled]="busy()">Удалить</button>
      </div>
    </dialog>
  `,
})
export class LotPage {
  private readonly api = inject(AssessmentApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('deleteDialog');
  readonly auth = inject(Auth);
  readonly item = signal<Assessment | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly busy = signal(false);
  readonly deleteError = signal('');
  constructor() {
    this.route.paramMap
      .pipe(
        tap(() => {
          this.item.set(null);
          this.error.set('');
          this.loading.set(true);
        }),
        switchMap((p) =>
          this.api.get(Number(p.get('id'))).pipe(
            catchError((e) => {
              this.error.set(errorText(e));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((r) => {
        this.item.set(r);
        this.loading.set(false);
      });
  }
  export(format: 'xml' | 'csv') {
    if (this.busy()) return;
    const id = this.item()!.id!;
    this.busy.set(true);
    this.error.set('');
    this.api
      .export(id, format)
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (blob) => {
          downloadReport(blob, id, format);
          this.busy.set(false);
        },
        error: (e) => {
          this.error.set(errorText(e));
          this.busy.set(false);
        },
      });
  }
  askDelete() {
    this.deleteError.set('');
    this.dialog().nativeElement.showModal();
  }
  cancelDelete() {
    if (!this.busy()) this.dialog().nativeElement.close();
  }
  remove() {
    if (this.busy()) return;
    this.busy.set(true);
    this.api
      .remove(this.item()!.id!)
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.dialog().nativeElement.close();
          void this.router.navigate(['/lots']);
        },
        error: (e) => {
          this.busy.set(false);
          this.deleteError.set(errorText(e));
        },
      });
  }
}
