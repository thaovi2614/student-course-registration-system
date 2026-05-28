import { test, expect } from '@playwright/test';

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

test('Login GV & save storage', async ({ page }) => {
  await page.goto(`${BASE}/login`);

  // Điền tài khoản + mật khẩu (đổi ENV theo máy bạn)
  await page.getByPlaceholder('MaSV / MaGV / Email')
            .fill(process.env.GV_USER ?? 'nguyenvanvi@gmail.com');
  await page.getByPlaceholder('Mật khẩu')
            .fill(process.env.GV_PASS ?? 'pass123');

  // Click đúng nút submit trong card (tránh nút nav)
  await Promise.all([
    page.waitForURL(/\/gv(\/|\?|$)/, { timeout: 15000 }),
    page.locator('.auth-card .form button.btn-primary').click(),
  ]);

  await expect(page).toHaveURL(/\/gv(\/|\?|$)/);

  // Lưu trạng thái
  await page.context().storageState({ path: 'storage/gv.json' });
});
