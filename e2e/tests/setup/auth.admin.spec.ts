import { test, expect } from '@playwright/test';

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

test('Login Admin & save storage', async ({ page }) => {
  await page.goto(`${BASE}/login`);

  await page.getByPlaceholder('MaSV / MaGV / Email')
            .fill(process.env.ADMIN_USER ?? 'lethiD@gmail.com');
  await page.getByPlaceholder('Mật khẩu')
            .fill(process.env.ADMIN_PASS ?? '123');

  await Promise.all([
    page.waitForURL(/\/admin(\/|\?|$)/, { timeout: 15000 }),
    page.locator('.auth-card .form button.btn-primary').click(),
  ]);

  await expect(page).toHaveURL(/\/admin(\/|\?|$)/);

  await page.context().storageState({ path: 'storage/admin.json' });
});
