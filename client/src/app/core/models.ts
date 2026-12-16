export type Result = 'NotRecorded' | 'Passed' | 'Failed';
export type Resource = 'fuel-grades' | 'gas-stations' | 'quality-checks';
export interface FuelGrade {
  id: number;
  name: string;
  fuelType: string;
  description: string | null;
}
export interface GasStation {
  id: number;
  name: string;
  city: string;
  address: string;
  organization: string;
}
export interface QualityCheck {
  id: number;
  fuelGradeId: number;
  gasStationId: number;
  checkedAtUtc: string;
  result: Result;
  comment: string | null;
}
export interface EntityMap {
  'fuel-grades': FuelGrade;
  'gas-stations': GasStation;
  'quality-checks': QualityCheck;
}
export interface CheckReport {
  id: number;
  fuel: string;
  station: string;
  checkedAtUtc: string;
  result: Result;
  comment: string | null;
}
export interface StationSummary {
  id: number;
  name: string;
  city: string;
  total: number;
  passed: number;
  failed: number;
  notRecorded: number;
}
export interface TokenResponse {
  token: string;
  role: 'guest' | 'admin';
  expiresAtUtc: string;
}
export interface Session extends TokenResponse {
  username: string;
}
export const resultLabels: Record<Result, string> = {
  NotRecorded: 'Не указан',
  Passed: 'Соответствует',
  Failed: 'Не соответствует',
};
export const resourcePaths: Record<Resource, string> = {
  'fuel-grades': '/fuel',
  'gas-stations': '/stations',
  'quality-checks': '/checks',
};
export type Row = { id: number; [key: string]: unknown };
export interface Column {
  key: string;
  label: string;
  type?: 'date' | 'result';
}
export function utcDate(value: string): Date {
  // checkedAtUtc is UTC even if a server serializer leaves out the suffix.
  return new Date(/(Z|[+-]\d{2}:\d{2})$/i.test(value) ? value : value + 'Z');
}
export function localInput(value: Date): string {
  return new Date(value.getTime() - value.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}
