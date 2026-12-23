import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

export interface IndicatorRule {
  code: string;
  name: string;
  unit: string;
  direction: 'min' | 'max';
  limit: number;
  target: number;
  weight: number;
  inputMin: number;
  inputMax: number;
}
export interface FuelRule {
  code: string;
  name: string;
  note: string;
  indicators: IndicatorRule[];
}
export interface AssessmentRequest {
  fuelCode: string;
  lotNumber: string;
  supplier: string;
  comment: string;
  measurements: Record<string, number | null>;
  weights: Record<string, number>;
}
export interface IndicatorAssessment {
  rule: IndicatorRule;
  value: number | null;
  weight: number;
  score: number | null;
  contribution: number | null;
  status: 'Passed' | 'Failed' | 'Missing';
  deviation: number | null;
}
export type AssessmentStatus = 'Passed' | 'Failed' | 'Incomplete';
export interface Assessment {
  id: number | null;
  createdAtUtc: string | null;
  fuelCode: string;
  fuelName: string;
  lotNumber: string;
  supplier: string | null;
  comment: string | null;
  status: AssessmentStatus;
  score: number | null;
  missingCount: number;
  violationCount: number;
  indicators: IndicatorAssessment[];
}
export const assessmentLabels: Record<AssessmentStatus, string> = {
  Passed: 'В пределах допуска',
  Failed: 'Есть нарушения',
  Incomplete: 'Недостаточно данных',
};
@Injectable({ providedIn: 'root' })
export class AssessmentApi {
  private readonly http = inject(HttpClient);
  rules() {
    return this.http.get<FuelRule[]>('/api/assessment/rules');
  }
  preview(body: AssessmentRequest) {
    return this.http.post<Assessment>('/api/assessment/preview', body);
  }
  save(body: AssessmentRequest) {
    return this.http.post<Assessment>('/api/assessment/checks', body);
  }
  list() {
    return this.http.get<Assessment[]>('/api/assessment/checks');
  }
  get(id: number) {
    return this.http.get<Assessment>(`/api/assessment/checks/${id}`);
  }
  remove(id: number) {
    return this.http.delete<void>(`/api/assessment/checks/${id}`);
  }
  compare(fuelCode: string, mode: string) {
    return this.http.get<Assessment[]>('/api/assessment/comparison', {
      params: { fuelCode, mode },
    });
  }
  export(id: number, format: 'xml' | 'csv') {
    return this.http.get(`/api/assessment/checks/${id}/export`, {
      params: { format },
      responseType: 'blob',
    });
  }
}
export function downloadReport(blob: Blob, id: number, format: string) {
  downloadFile(blob, `fuel-check-${id}.${format}`);
}
export function downloadFile(blob: Blob, filename: string) {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = filename;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
