import { DestroyRef, inject, Injectable, WritableSignal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';
import { CheckReport, EntityMap, Resource, StationSummary } from './models';

@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);
  list<K extends Resource>(resource: K) {
    return this.http.get<EntityMap[K][]>(`/api/${resource}`);
  }
  get<K extends Resource>(resource: K, id: number) {
    return this.http.get<EntityMap[K]>(`/api/${resource}/${id}`);
  }
  create<K extends Resource>(resource: K, body: object) {
    return this.http.post<EntityMap[K]>(`/api/${resource}`, body);
  }
  update(resource: Resource, id: number, body: object) {
    return this.http.put<void>(`/api/${resource}/${id}`, body);
  }
  remove(resource: Resource, id: number) {
    return this.http.delete<void>(`/api/${resource}/${id}`);
  }
  stationChecks(id: number) {
    return this.http.get<CheckReport[]>(`/api/reports/stations/${id}/checks`);
  }
  fuelChecks(id: number) {
    return this.http.get<CheckReport[]>(`/api/reports/fuel-grades/${id}/checks`);
  }
  failedChecks() {
    return this.http.get<CheckReport[]>('/api/reports/failed-checks');
  }
  stationSummary() {
    return this.http.get<StationSummary[]>('/api/reports/station-summary');
  }
}
export function errorText(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return 'Не удалось выполнить запрос.';
  if (error.status === 0 || error.status >= 500) return 'Сервер недоступен. Повторите запрос.';
  if (typeof error.error?.message === 'string') return error.error.message;
  if (error.status === 401) return 'Войдите в систему.';
  if (error.status === 403) return 'Недостаточно прав.';
  if (error.status === 404) return 'Запись не найдена.';
  if (error.status === 409) return 'Сначала удалите связанные проверки.';
  if (error.status === 400) return 'Проверьте заполненные поля.';
  return 'Не удалось выполнить запрос.';
}

// Shared lifecycle for one-shot HTTP requests (not route-driven streams).
export function runRequest<T>(request: Observable<T>, destroy: DestroyRef,
  busy: WritableSignal<boolean>, error: WritableSignal<string>, next: (value: T) => void) {
  busy.set(true);
  error.set('');
  request.pipe(takeUntilDestroyed(destroy)).subscribe({
    next: value => { busy.set(false); next(value); },
    error: e => { error.set(errorText(e)); busy.set(false); },
  });
}
