import { test, expect, Page } from '@playwright/test';
async function admin(page: Page) {
  await page.goto('/login');
  await page.getByLabel('Логин', { exact: true }).fill('admin');
  await page.getByLabel('Пароль', { exact: true }).fill(process.env['FUEL_E2E_ADMIN_PASSWORD']!);
  await page.getByRole('button', { name: 'Войти', exact: true }).click();
  await expect(page.getByText('Администратор', { exact: true })).toBeVisible();
}
async function guest(page: Page, path = '/') {
  await page.goto(path);
  await expect(page.getByRole('heading', { name: 'Вход', exact: true })).toBeVisible();
  await expect(page.getByRole('navigation', { name: 'Основное меню' })).toHaveCount(0);
  await page.getByRole('button', { name: 'Войти как гость' }).click();
  await expect(page.getByText('Гость', { exact: true })).toBeVisible();
}
const save = (page: Page) => page.getByRole('button', { name: 'Сохранить', exact: true }).click();
test('таблицы, сортировка, поиск, фильтры, карточки и маршруты', async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', (e) => errors.push(e.message));
  await guest(page, '/fuel');
  await expect(page.locator('tbody tr')).toHaveCount(4);
  await page.getByRole('button', { name: 'Марка', exact: false }).click();
  await expect(page.locator('th').filter({ hasText: 'Марка' })).toHaveAttribute(
    'aria-sort',
    'ascending',
  );
  await page.getByRole('button', { name: 'Марка', exact: false }).click();
  await expect(page.locator('th').filter({ hasText: 'Марка' })).toHaveAttribute(
    'aria-sort',
    'descending',
  );
  await page.getByLabel('Вид топлива', { exact: true }).selectOption('Дизельное топливо');
  await expect(page.locator('tbody tr')).toHaveCount(1);
  await page.getByRole('button', { name: 'Карточки', exact: true }).click();
  await expect(page.locator('.record-card')).toHaveCount(1);
  await page.reload();
  await expect(page.locator('.record-card')).toHaveCount(1);
  await page.getByLabel('Поиск', { exact: true }).fill('нет такого топлива');
  await expect(page.getByText('Записей нет', { exact: true })).toBeVisible();
  await page.getByRole('link', { name: 'Проверки', exact: true }).click();
  await expect(page.locator('tbody tr')).toHaveCount(3);
  await page.getByLabel('Результат', { exact: true }).selectOption('Failed');
  await expect(page.locator('tbody tr')).toHaveCount(1);
  await page.getByRole('link', { name: /^Открыть запись/ }).click();
  await expect(page.getByRole('heading', { name: /Проверка №/ })).toBeVisible();
  await expect(page.getByText('Учебный пример несоответствия.', { exact: true })).toBeVisible();
  expect(errors).toEqual([]);
});
test('форма входа, неверный пароль, гостевая роль и охрана маршрутов', async ({ page }) => {
  await page.goto('/');
  await expect(page).toHaveURL(/login/);
  await expect(page.getByRole('navigation', { name: 'Основное меню' })).toHaveCount(0);
  await page.goto('/reports');
  await expect(page).toHaveURL(/login\?returnUrl/);
  await page.getByRole('button', { name: 'Войти', exact: true }).click();
  await expect(page.getByText('Введите логин.')).toBeVisible();
  await expect(page.getByText('Введите пароль.')).toBeVisible();
  await page.getByLabel('Логин', { exact: true }).fill('admin');
  await page.getByLabel('Пароль', { exact: true }).fill('wrong');
  await page.getByRole('button', { name: 'Войти', exact: true }).click();
  await expect(page.getByRole('alert')).toHaveText('Неверный логин или пароль.');
  await page.getByRole('button', { name: 'Войти как гость' }).click();
  await expect(page).toHaveURL('/reports');
  await expect(page.locator('tbody tr')).toHaveCount(2);
  await page.goto('/fuel');
  await expect(page.getByRole('link', { name: 'Добавить', exact: true })).toHaveCount(0);
  await expect(page.getByRole('button', { name: /^Удалить запись/ })).toHaveCount(0);
  await page.goto('/fuel/new');
  await expect(page).toHaveURL('/checks');
  await page.getByRole('button', { name: 'Выйти' }).click();
  await page.goto('/stations/1/edit');
  await expect(page).toHaveURL(/login/);
});
test('полный CRUD трёх сущностей, валидация, отчёты и конфликт удаления', async ({ page }) => {
  await admin(page);
  await page.getByRole('link', { name: 'Топливо', exact: true }).click();
  await expect(page).toHaveURL('/fuel');
  await page.getByRole('link', { name: 'Добавить', exact: true }).click();
  await expect(page).toHaveURL('/fuel/new');
  await save(page);
  await expect(page.getByText('Заполните поле.', { exact: true })).toHaveCount(2);
  await page.getByLabel('Марка', { exact: false }).fill('Тест АИ-100');
  await page.getByLabel('Вид топлива', { exact: false }).selectOption('Бензин');
  await page.getByLabel('Описание').fill('Контрольный образец');
  await save(page);
  await expect(page).toHaveURL('/fuel');
  let row = page.locator('tbody tr').filter({ hasText: 'Тест АИ-100' });
  await row.getByRole('link', { name: /^Изменить/ }).click();
  await expect(page).toHaveURL(/\/fuel\/\d+\/edit$/);
  const fuelId = page.url().match(/fuel\/(\d+)/)![1];
  await page.getByLabel('Марка', { exact: false }).fill('Тест АИ-100 обновлён');
  await save(page);
  await expect(page).toHaveURL('/fuel');
  await page.getByRole('link', { name: 'АЗС', exact: true }).click();
  await expect(page).toHaveURL('/stations');
  await page.getByRole('link', { name: 'Добавить', exact: true }).click();
  await expect(page).toHaveURL('/stations/new');
  for (const [label, value] of [
    ['Название', 'Тест АЗС'],
    ['Город', 'Тула'],
    ['Адрес', 'Тестовая, 7'],
    ['Организация', 'Тестовая сеть'],
  ])
    await page.getByLabel(label, { exact: false }).fill(value);
  await save(page);
  await expect(page).toHaveURL('/stations');
  row = page.locator('tbody tr').filter({ hasText: 'Тест АЗС' });
  await row.getByRole('link', { name: /^Изменить/ }).click();
  await expect(page).toHaveURL(/\/stations\/\d+\/edit$/);
  const stationId = page.url().match(/stations\/(\d+)/)![1];
  await page.getByLabel('Адрес').fill('Тестовая, 8');
  await save(page);
  await expect(page).toHaveURL('/stations');
  await page.getByRole('link', { name: 'Проверки', exact: true }).click();
  await expect(page).toHaveURL('/checks');
  await page.getByRole('link', { name: 'Добавить', exact: true }).click();
  await expect(page).toHaveURL('/checks/new');
  await page
    .locator('form')
    .getByLabel('АЗС', { exact: false })
    .selectOption({ label: 'Тест АЗС' });
  await page
    .locator('form')
    .getByLabel('Топливо', { exact: false })
    .selectOption({ label: 'Тест АИ-100 обновлён' });
  await page.getByLabel('Результат').selectOption({ label: 'Не соответствует' });
  await page.getByLabel('Дата и время').fill('2099-01-01T10:00');
  await save(page);
  await expect(page.getByText('Укажите причину несоответствия.')).toBeVisible();
  await expect(page.getByText('Укажите дату не позднее текущей.')).toBeVisible();
  await page.getByLabel('Дата и время').fill('2026-01-01T10:00');
  await page.getByLabel('Комментарий').fill('Тестовая примесь');
  const createRequest = page.waitForRequest(
    (r) => r.method() === 'POST' && r.url().endsWith('/api/quality-checks'),
  );
  await save(page);
  const body = (await createRequest).postDataJSON();
  expect(body.checkedAt).toMatch(/Z$/);
  expect(body.gasStationId).toBe(Number(stationId));
  await expect(page).toHaveURL('/checks');
  row = page.locator('tbody tr').filter({ hasText: 'Тестовая примесь' });
  await row.getByRole('link', { name: /^Изменить/ }).click();
  await page.getByLabel('Комментарий').fill('Тестовая причина');
  await save(page);
  await expect(page).toHaveURL('/checks');
  await page.getByRole('link', { name: 'Отчёты', exact: true }).click();
  await page.getByLabel('Отчёт', { exact: true }).selectOption('failed');
  await expect(page.getByText('Тестовая причина', { exact: true })).toBeVisible();
  await page.getByLabel('Отчёт', { exact: true }).selectOption('station');
  await page.getByLabel('АЗС', { exact: true }).selectOption(stationId);
  await expect(page.locator('tbody tr')).toHaveCount(1);
  await page.getByLabel('Отчёт', { exact: true }).selectOption('fuel');
  await page.getByLabel('Топливо', { exact: true }).selectOption(fuelId);
  await expect(page.locator('tbody tr')).toHaveCount(1);
  await page.getByLabel('Отчёт', { exact: true }).selectOption('summary');
  await expect(page.locator('tbody tr').filter({ hasText: 'Тест АЗС' })).toBeVisible();
  await page.getByRole('link', { name: 'Топливо', exact: true }).click();
  row = page.locator('tbody tr').filter({ hasText: 'Тест АИ-100 обновлён' });
  await row.getByRole('button', { name: /^Удалить/ }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Удалить', exact: true }).click();
  await expect(page.getByRole('dialog').getByRole('alert')).toHaveText(
    'Сначала удалите связанные проверки качества.',
  );
  await page.getByRole('button', { name: 'Отмена', exact: true }).click();
  await page.getByRole('link', { name: 'Проверки', exact: true }).click();
  row = page.locator('tbody tr').filter({ hasText: 'Тестовая причина' });
  await row.getByRole('button', { name: /^Удалить/ }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Удалить', exact: true }).click();
  await expect(page.getByRole('dialog')).not.toBeVisible();
  for (const [path, name] of [
    ['/fuel', 'Тест АИ-100 обновлён'],
    ['/stations', 'Тест АЗС'],
  ]) {
    await page.goto(path);
    row = page.locator('tbody tr').filter({ hasText: name });
    await row.getByRole('button', { name: /^Удалить/ }).click();
    await page.getByRole('dialog').getByRole('button', { name: 'Удалить', exact: true }).click();
    await expect(row).toHaveCount(0);
  }
});
test('сервер проверяет пароль, роль, данные и неизвестные маршруты API', async ({ request }) => {
  expect(
    (
      await request.post('/api/auth/login', { data: { username: 'admin', password: 'bad' } })
    ).status(),
  ).toBe(401);
  expect((await request.post('/api/auth/login', { data: {} })).status()).toBe(400);
  const guest = await (await request.get('/api/auth/token')).json();
  const adminToken = await (await request.get('/api/auth/token/secret')).json();
  const headers = { Authorization: `Bearer ${guest.token}` };
  expect((await request.get('/api/reports/station-summary')).status()).toBe(401);
  expect((await request.get('/api/reports/station-summary', { headers })).status()).toBe(200);
  expect(
    (
      await request.post('/api/fuel-grades', {
        headers,
        data: { name: 'Test', fuelType: 'Бензин' },
      })
    ).status(),
  ).toBe(403);
  expect(
    (
      await request.post('/api/quality-checks', {
        headers: { Authorization: `Bearer ${adminToken.token}` },
        data: {
          fuelGradeId: 1,
          gasStationId: 1,
          checkedAt: '2026-01-01T12:00:00Z',
          result: 'Failed',
          comment: '',
        },
      })
    ).status(),
  ).toBe(400);
  for (const fuelType of ['Сжиженный газ', 'Сжатый природный газ']) {
    const adminHeaders = { Authorization: `Bearer ${adminToken.token}` };
    const created = await request.post('/api/fuel-grades', {
      headers: adminHeaders,
      data: { name: 'Тест газомоторного топлива', fuelType },
    });
    expect(created.status()).toBe(201);
    const item = await created.json();
    expect(item.fuelType).toBe(fuelType);
    expect((await request.delete('/api/fuel-grades/' + item.id, { headers: adminHeaders })).status()).toBe(204);
  }
  expect((await request.get('/api/missing')).status()).toBe(404);
  expect((await request.get('/api/fuel-grades/999999')).status()).toBe(404);
});
test('ошибка сети и повторная загрузка', async ({ page }) => {
  await page.route('**/api/gas-stations', (route) => route.abort());
  await guest(page, '/stations');
  await expect(page.getByRole('alert')).toContainText('Сервер недоступен.');
  await page.unroute('**/api/gas-stations');
  await page.getByRole('button', { name: 'Повторить' }).click();
  await expect(page.locator('tbody tr')).toHaveCount(2);
  await admin(page);
  await page.route('**/api/fuel-grades', (route) => route.abort());
  await page.goto('/reports');
  await expect(page.getByRole('alert')).toContainText('Сервер недоступен.');
  await page.unroute('**/api/fuel-grades');
  await page.getByRole('button', { name: 'Повторить' }).click();
  await expect(page.locator('tbody tr')).toHaveCount(2);
});
test('сессия сохраняется при обновлении, неверный токен возвращает к входу', async ({ page }) => {
  await admin(page);
  await page.reload();
  await expect(page.getByText('Администратор', { exact: true })).toBeVisible();
  await page.evaluate(() => {
    const key = 'fuel-quality-session';
    const value = JSON.parse(sessionStorage.getItem(key)!);
    value.token = 'invalid';
    sessionStorage.setItem(key, JSON.stringify(value));
  });
  await page.goto('/reports');
  await expect(page).toHaveURL(/login/);
  await expect(page.getByRole('heading', { name: 'Вход', exact: true })).toBeVisible();
  await expect(page.getByRole('navigation', { name: 'Основное меню' })).toHaveCount(0);
});
test('мобильный экран и обновление вложенного маршрута', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await guest(page, '/checks?view=cards');
  await expect(page.locator('.record-card')).toHaveCount(3);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page
    .locator('.record-card')
    .first()
    .getByRole('link', { name: /^Открыть/ })
    .click();
  await expect(page).toHaveURL(/\/checks\/\d+$/);
  await page.reload();
  await expect(page.getByRole('heading', { name: /Проверка №/ })).toBeVisible();
  await page.goto('/checks/999999');
  await expect(page.getByRole('alert')).toHaveText('Запись не найдена.');
  await page.goto('/missing-page');
  await expect(page.getByRole('heading', { name: 'Страница не найдена' })).toBeVisible();
});
