import { Column, Resource } from './models';
export const fuelTypes = ["Бензин","Дизельное топливо","Сжиженный газ","Сжатый природный газ"];
export interface Field {
  key: string;
  label: string;
  type?: 'textarea' | 'select' | 'date';
  required?: boolean;
  max?: number;
  options?: { value: string; label: string }[];
}
export interface Catalog {
  resource: Resource;
  title: string;
  single: string;
  columns: Column[];
  fields: Field[];
}
export const catalogs: Record<Resource, Catalog> = {
  'fuel-grades': {
    resource: 'fuel-grades',
    title: 'Топливо',
    single: 'Марка топлива',
    columns: [
      { key: 'id', label: '№' },
      { key: 'name', label: 'Марка' },
      { key: 'fuelType', label: 'Вид топлива' },
      { key: 'description', label: 'Описание' },
    ],
    fields: [
      { key: 'name', label: 'Марка', required: true, max: 100 },
      {
        key: 'fuelType',
        label: 'Вид топлива',
        required: true,
        type: 'select',
        options: fuelTypes.map((value) => ({ value, label: value })),
      },
      { key: 'description', label: 'Описание', type: 'textarea', max: 1000 },
    ],
  },
  'gas-stations': {
    resource: 'gas-stations',
    title: 'АЗС',
    single: 'АЗС',
    columns: [
      { key: 'id', label: '№' },
      { key: 'name', label: 'Название' },
      { key: 'city', label: 'Город' },
      { key: 'address', label: 'Адрес' },
      { key: 'organization', label: 'Организация' },
    ],
    fields: [
      { key: 'name', label: 'Название', required: true, max: 100 },
      { key: 'city', label: 'Город', required: true, max: 100 },
      { key: 'address', label: 'Адрес', required: true, max: 200 },
      { key: 'organization', label: 'Организация', required: true, max: 100 },
    ],
  },
  'quality-checks': {
    resource: 'quality-checks',
    title: 'Проверки',
    single: 'Проверка',
    columns: [
      { key: 'id', label: '№' },
      { key: 'checkedAtUtc', label: 'Дата', type: 'date' },
      { key: 'station', label: 'АЗС' },
      { key: 'fuel', label: 'Топливо' },
      { key: 'result', label: 'Результат', type: 'result' },
      { key: 'comment', label: 'Комментарий' },
    ],
    fields: [
      { key: 'gasStationId', label: 'АЗС', required: true, type: 'select' },
      { key: 'fuelGradeId', label: 'Топливо', required: true, type: 'select' },
      { key: 'checkedAt', label: 'Дата и время', required: true, type: 'date' },
      {
        key: 'result',
        label: 'Результат',
        required: true,
        type: 'select',
        options: [
          { value: 'NotRecorded', label: 'Не указан' },
          { value: 'Passed', label: 'Соответствует' },
          { value: 'Failed', label: 'Не соответствует' },
        ],
      },
      { key: 'comment', label: 'Комментарий', type: 'textarea', max: 1000 },
    ],
  },
};
