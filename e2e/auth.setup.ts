import { chromium, FullConfig } from '@playwright/test';

async function globalSetup(config: FullConfig) {
  const browser = await chromium.launch();
  const page = await browser.newPage();
  const base = process.env.BASE_URL || 'http://localhost:5142';

  await page.goto(base + '/login');
  await page.getByPlaceholder('Tài khoản').fill('sv001');   // đổi theo account thực
  await page.getByPlaceholder('Mật khẩu').fill('123456');    // đổi theo account thực
  await page.getByRole('button', { name: /đăng nhập/i }).click();

  await page.waitForURL(/\/sv($|\/)/);  // vào trang chính SV
  await page.context().storageState({ path: 'storage/sv.json' });
  await browser.close();
}
export default globalSetup;
