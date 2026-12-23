import { Component, input } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { Assessment, assessmentLabels } from '../core/assessment';

@Component({
  selector: 'app-assessment-result',
  imports: [DecimalPipe],
  template: `
    @let r = result();
    <section
      class="result-summary"
      [class.has-violations]="r.violationCount > 0"
      aria-label="Результат расчёта"
    >
      <div>
        <h2>Результат: {{ r.lotNumber }}</h2>
        <div class="score-value">
          {{ r.score === null ? '—' : (r.score | number: '1.2-3') }}<span> / 10</span>
        </div>
        <span class="badge" [class]="'badge ' + r.status">{{ labels[r.status] }}</span>
      </div>
    </section>
    <div class="table-scroll">
      <table class="assessment-results">
        <caption class="sr-only">
          Баллы и вклад каждого показателя в общую оценку
        </caption>
        <thead>
          <tr>
            <th>Показатель</th>
            <th>Значение / предел</th>
            <th>Балл</th>
            <th>Вес</th>
            <th>Вклад</th>
          </tr>
        </thead>
        <tbody>
          @for (i of r.indicators; track i.rule.code) {
            <tr [class.violation-row]="i.status === 'Failed'">
              <td>
                {{ i.rule.name
                }}<small class="row-note">
                  @if (i.status === 'Failed') {
                    Отклонение {{ i.deviation | number: '1.0-3' }} {{ i.rule.unit }}
                  } @else if (i.status === 'Missing') {
                    Нет измерения
                  }
                </small>
              </td>
              <td>
                {{ i.value === null ? '—' : (i.value | number: '1.0-3') }} /
                {{ i.rule.direction === 'min' ? '≥' : '≤' }} {{ i.rule.limit
                }}<small class="row-note">{{ i.rule.unit }}</small>
              </td>
              <td>{{ i.score === null ? '—' : (i.score | number: '1.0-3') }}</td>
              <td>{{ i.weight * 100 | number: '1.0-2' }} %</td>
              <td>
                <strong>{{
                  i.contribution === null ? '—' : (i.contribution | number: '1.2-3')
                }}</strong>
              </td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class AssessmentResult {
  readonly result = input.required<Assessment>();
  readonly labels = assessmentLabels;
}
