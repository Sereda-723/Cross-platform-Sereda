import '@angular/compiler';
import { describe, expect, it } from 'vitest';
import { FormControl, FormGroup } from '@angular/forms';
import { checkRules, nonBlank } from './validation';
import { localInput, utcDate } from './models';
const check = (result: string, comment: string, checkedAt = '2020-01-01T10:00') =>
  new FormGroup(
    {
      result: new FormControl(result),
      comment: new FormControl(comment),
      checkedAt: new FormControl(checkedAt),
    },
    checkRules,
  );
describe('Правила ввода', () => {
  it('отклоняет строку из пробелов', () =>
    expect(new FormControl('   ', nonBlank).valid).toBe(false));
  it('требует причину только для Failed', () => {
    expect(check('Failed', '').hasError('comment')).toBe(true);
    expect(check('Failed', '   ').hasError('comment')).toBe(true);
    expect(check('Failed', 'Примесь').valid).toBe(true);
    expect(check('Passed', '').valid).toBe(true);
    expect(check('NotRecorded', '').valid).toBe(true);
  });
  it('отклоняет будущую, пустую и неверную дату', () => {
    for (const date of ['2099-01-01T12:00', '', 'invalid'])
      expect(check('Passed', '', date).hasError('date')).toBe(true);
  });
  it('обновляет требование причины при изменении результата', () => {
    const form = check('Passed', '');
    form.controls.result.setValue('Failed');
    expect(form.invalid).toBe(true);
    form.controls.comment.setValue('Причина');
    expect(form.valid).toBe(true);
  });
});
describe('Дата сервера и местное время', () => {
  it('считает checkedAtUtc без суффикса временем UTC', () =>
    expect(utcDate('2026-01-01T10:00:00').toISOString()).toBe('2026-01-01T10:00:00.000Z'));
  it('сохраняет явное смещение', () =>
    expect(utcDate('2026-01-01T10:00:00+03:00').toISOString()).toBe('2026-01-01T07:00:00.000Z'));
  it('переводит ввод местного времени обратно без сдвига', () => {
    const date = new Date(2026, 0, 1, 15, 30);
    expect(new Date(localInput(date)).getTime()).toBe(date.getTime());
  });
});
