import { test, expect, Page, APIRequestContext } from '@playwright/test';
import { readFile } from 'node:fs/promises';

const sample = (lotNumber = 'B-104') => ({
  fuelCode: 'ai95',
  lotNumber,
  supplier: 'Контрольный пример',
  comment: '',
  measurements: { RON: 97, MON: 87, S: 1.9, BENZENE: 0.2, RESIN: 1.4, INDUCTION: 600 },
});
async function token(request: APIRequestContext, admin = false) {
  const response = admin
    ? await request.post('/api/auth/login', {
        data: { username: 'admin', password: process.env['FUEL_E2E_ADMIN_PASSWORD'] },
      })
    : await request.get('/api/auth/token');
  expect(response.ok()).toBe(true);
  return { Authorization: `Bearer ${(await response.json()).token}` };
}
async function fillSample(page: Page, diesel = false) {
  await page.getByLabel('Марка топлива', { exact: true }).selectOption(diesel ? 'diesel-winter' : 'ai95');
  await page.getByLabel('Номер партии').fill(diesel ? 'D-206' : 'B-104');
  const values = diesel ? { CN:55, FLASH:70, S:1.9, WATER:50, WEAR:300 } : sample().measurements;
  for (const [key, value] of Object.entries(values)) await page.locator('#value-' + key).fill(String(value));
}
async function enter(page: Page, admin = false, path = '/assessment') {
  await page.goto(path);
  if (admin) {
    await page.getByLabel('Логин', { exact: true }).fill('admin');
    await page.getByLabel('Пароль', { exact: true }).fill(process.env['FUEL_E2E_ADMIN_PASSWORD']!);
    await page.getByRole('button', { name: 'Войти', exact: true }).click();
  } else await page.getByRole('button', { name: 'Войти как гость' }).click();
  await expect(page).toHaveURL(path);
}

test('сервер рассчитывает примеры, пропуски и границы без записи в архив', async ({ request }) => {
  const headers = await token(request);
  const before = await (await request.get('/api/assessment/checks', { headers })).json();
  const preview = async (data: object) => {
    const response = await request.post('/api/assessment/preview', { headers, data });
    expect(response.status()).toBe(200);
    return response.json();
  };
  const good = await preview({ ...sample(), score: 100, status: 'Failed' });
  expect(good.score).toBeCloseTo(9.7, 12);
  expect(good.status).toBe('Passed');
  expect(good.id).toBeNull();
  const bad = await preview({ ...sample(), measurements: { ...sample().measurements, S: 12 } });
  expect(bad.score).toBeCloseTo(7.9, 12);
  expect(bad.status).toBe('Failed');
  expect(
    bad.indicators.find((i: { rule: { code: string } }) => i.rule.code === 'S').deviation,
  ).toBe(2);
  const incomplete = await preview({
    ...sample(),
    measurements: { ...sample().measurements, S: null },
  });
  expect(incomplete.score).toBeNull();
  expect(incomplete.missingCount).toBe(1);
  const zero = await preview({ ...sample(), measurements: { ...sample().measurements, S: 0 } });
  expect(zero.score).toBeCloseTo(9.9, 12);
  expect(zero.missingCount).toBe(0);
  const after = await (await request.get('/api/assessment/checks', { headers })).json();
  expect(after.length).toBe(before.length);
});

test('авторизация и серверная валидация нового API', async ({ request }) => {
  expect((await request.get('/api/assessment/checks')).status()).toBe(401);
  const headers = await token(request);
  expect((await request.post('/api/assessment/checks', { headers, data: sample() })).status()).toBe(
    403,
  );
  for (const data of [
    { ...sample(), fuelCode: 'unsupported' },
    { ...sample(), lotNumber: '  ' },
    { ...sample(), weights: { S: 1 } },
    { ...sample(), measurements: { ...sample().measurements, S: -1 } },
    { ...sample(), measurements: { ...sample().measurements, unknown: 1 } },
  ])
    expect((await request.post('/api/assessment/preview', { headers, data })).status()).toBe(400);
  expect(
    (
      await request.get('/api/assessment/comparison?fuelCode=ai95&mode=unknown', { headers })
    ).status(),
  ).toBe(400);
  expect((await request.get('/api/assessment/checks/999999', { headers })).status()).toBe(404);
  expect((await request.get('/api/missing-assessment-route')).status()).toBe(404);
});

test('форма считает на сервере и убирает устаревший результат при изменении', async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', (e) => errors.push(e.message));
  await enter(page);
  await fillSample(page);
  await page.getByRole('button', { name: 'Рассчитать оценку', exact: true }).click();
  const result = page.getByRole('region', { name: 'Предварительная оценка' });
  await expect(result.locator('.score-value')).toContainText('9,70');
  await expect(result.locator('tbody tr')).toHaveCount(6);
  await page.getByRole('spinbutton', { name: /^Содержание серы/ }).fill('12');
  await expect(result).toHaveCount(0);
  await page.getByRole('button', { name: 'Рассчитать оценку', exact: true }).click();
  await expect(result.locator('.score-value')).toContainText('7,90');
  await expect(result.getByText('Отклонение 2 мг/кг')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Сохранить проверку' })).toHaveCount(0);
  await fillSample(page, true);
  await page.getByRole('button', { name: 'Рассчитать оценку', exact: true }).click();
  await expect(result.getByText('Недостаточно данных', { exact: true })).toBeVisible();
  await expect(result.locator('.score-value')).toContainText('—');
  expect(errors).toEqual([]);
});

test('сохранение, XML/CSV, повторная проверка и исключение из рейтинга', async ({
  page,
  request,
}) => {
  const headers = await token(request, true);
  const lot = `UI-${Date.now()}`;
  const ids: number[] = [];
  try {
    await enter(page, true);
    await fillSample(page);
    await page.getByLabel('Номер партии').fill(lot);
    await page.getByLabel('Поставщик', { exact: true }).fill('Лаборатория <&>');
    await page.getByRole('button', { name: 'Рассчитать оценку', exact: true }).click();
    await page.getByRole('button', { name: 'Сохранить проверку', exact: true }).click();
    await expect(page).toHaveURL(/\/lots\/\d+$/);
    ids.push(Number(page.url().split('/').pop()));
    await page.reload();
    await expect(page.locator('.score-value')).toContainText('9,70');
    const xmlResponse = await request.get('/api/assessment/checks/' + ids[0] + '/export?format=xml', { headers });
    expect(xmlResponse.ok()).toBe(true);
    const xml = await xmlResponse.text();
    expect(xml).toContain('<Score>9.7</Score>');
    expect(xml).toContain('&lt;&amp;&gt;');
    const csvEvent = page.waitForEvent('download');
    await page.getByRole('button', { name: 'Таблица CSV' }).click();
    const csv = await csvEvent;
    expect(csv.suggestedFilename()).toMatch(/\.csv$/);
    expect(await readFile((await csv.path())!, 'utf8')).toContain('Партия;Топливо;');
    await page.getByRole('link', { name: 'Повторная проверка' }).click();
    await expect(page.getByLabel('Номер партии')).toHaveValue(lot);
    await page.getByRole('spinbutton', { name: /^Содержание серы/ }).fill('12');
    await page.getByRole('button', { name: 'Рассчитать оценку', exact: true }).click();
    await page.getByRole('button', { name: 'Сохранить проверку', exact: true }).click();
    await expect(page).toHaveURL(/\/lots\/\d+$/);
    ids.push(Number(page.url().split('/').pop()));
    await page.getByRole('link', { name: 'Сравнение', exact: true }).click();
    await expect(page.locator('.ranking-row').first()).toBeVisible();
    await expect(page.locator('.ranking-row').filter({ hasText: lot })).toHaveCount(0);
    await page.getByRole('link', { name: 'Архив партий', exact: true }).click();
    await page.getByLabel('Поиск партии').fill(lot);
    await expect(page.locator('tbody tr')).toHaveCount(2);
    const archiveEvent = page.waitForEvent('download');
    await page.getByRole('button', { name: 'Выгрузить CSV' }).click();
    const archive = await archiveEvent;
    expect(archive.suggestedFilename()).toBe('fuel-archive.csv');
    expect(await readFile((await archive.path())!, 'utf8')).toContain(lot);
  } finally {
    for (const id of ids)
      expect((await request.delete(`/api/assessment/checks/${id}`, { headers })).status()).toBe(
        204,
      );
  }
});

test('сравнение по профилю и равные веса через API', async ({ page, request }) => {
  await enter(page, false, '/comparison');
  await expect(page.locator('.ranking-row').first()).toContainText('B-104');
  await expect(page.locator('.ranking-row').filter({ hasText: 'B-105' })).toHaveCount(0);
  const headers = await token(request);
  const equal = await request.get('/api/assessment/comparison?fuelCode=ai95&mode=equal', { headers });
  expect(equal.ok()).toBe(true);
  expect((await equal.json())[0].lotNumber).toBe('B-113');
  await page.getByLabel('Марка топлива', { exact: true }).selectOption('diesel-winter');
  await expect(page.locator('.ranking-row').first()).toContainText('D-205');
  await expect(page.locator('.ranking-row').filter({ hasText: 'D-206' })).toHaveCount(0);
});

test('расчёт и архив доступны на узком экране без горизонтальной прокрутки страницы', async ({
  page,
}) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await enter(page);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await fillSample(page);
  await page.getByRole('button', { name: 'Рассчитать оценку', exact: true }).click();
  await expect(page.locator('.score-value')).toContainText('9,70');
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page
    .getByRole('navigation', { name: 'Основное меню' })
    .getByRole('link', { name: 'Архив партий' })
    .click();
  await page.getByRole('button', { name: 'Карточки', exact: true }).click();
  await expect(page.locator('.lot-card')).toHaveCount(5);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
});


test('скриншоты упрощённого интерфейса', async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 1080 });
  await page.goto('/login');
  await expect(page.getByRole('heading', { name: 'Вход' })).toBeVisible();
  await page.screenshot({ path: 'test-results/screenshots/01-login.png', fullPage: true });
  await enter(page, true);
  await expect(page.locator('#value-RON')).toBeVisible();
  await page.screenshot({ path: 'test-results/screenshots/02-assessment.png', fullPage: true });
  await fillSample(page);
  await page.getByRole('button', { name: 'Рассчитать оценку' }).click();
  await expect(page.locator('.score-value')).toContainText('9,70');
  await page.screenshot({ path: 'test-results/screenshots/03-result.png', fullPage: true });
  await page.goto('/lots');
  await expect(page.locator('tbody tr')).toHaveCount(5);
  await page.screenshot({ path: 'test-results/screenshots/04-archive.png', fullPage: true });
  await page.getByRole('button', { name: 'Карточки', exact: true }).click();
  await expect(page.locator('.lot-card')).toHaveCount(5);
  await page.screenshot({ path: 'test-results/screenshots/05-cards.png', fullPage: true });
  await page.goto('/comparison');
  await expect(page.locator('.ranking-row').first()).toContainText('B-104');
  await page.screenshot({ path: 'test-results/screenshots/06-comparison.png', fullPage: true });
});


test('попарные сравнения применяют согласованные веса', async ({ page }) => {
  await enter(page);
  await fillSample(page);
  await page.getByRole('button', { name: 'Настроить веса' }).click();
  await page.getByRole('button', { name: 'Попарные сравнения' }).click();
  await expect(page.locator('.pair-line')).toHaveCount(15);
  await expect(page.locator('.consistency')).toContainText('0.000');
  await page.getByRole('button', { name: 'Применить веса' }).click();
  await page.getByRole('button', { name: 'Рассчитать оценку' }).click();
  await expect(page.locator('.score-value')).toContainText('9,667');
});
