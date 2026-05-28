import { test, expect } from '@playwright/test';

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

test('Login SV & save storage', async ({ page }) => {
  await page.goto(`${BASE}/login`);

  // Điền tài khoản + mật khẩu (đổi ENV theo máy bạn)
  await page.getByPlaceholder('MaSV / MaGV / Email')
            .fill(process.env.SV_USER ?? 'trandinhhung@gmail.com');
  await page.getByPlaceholder('Mật khẩu')
            .fill(process.env.SV_PASS ?? 'pass789');

  // Click đúng nút submit trong card login (không có <form>, dùng .form)
  await Promise.all([
    page.waitForURL(/\/sv(\/|\?|$)/, { timeout: 15000 }),
    page.locator('.auth-card .form button.btn-primary').click()
  ]);

  // Xác nhận đã vào khu vực SV
  await expect(page).toHaveURL(/\/sv(\/|\?|$)/);

  // Lưu trạng thái đăng nhập
  await page.context().storageState({ path: 'storage/sv.json' });
});
