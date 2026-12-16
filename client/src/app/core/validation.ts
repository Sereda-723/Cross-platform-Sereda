import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
export const nonBlank: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  typeof control.value === 'string' && !control.value.trim() ? { required: true } : null;
export const checkRules: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value = control.value;
  const errors: ValidationErrors = {};
  const timestamp = new Date(value.checkedAt).getTime();
  if (!Number.isFinite(timestamp) || timestamp > Date.now()) errors['date'] = true;
  if (value.result === 'Failed' && !String(value.comment ?? '').trim()) errors['comment'] = true;
  return Object.keys(errors).length ? errors : null;
};
