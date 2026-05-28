import { test, expect } from '@playwright/test';

test('TC1_Trang chủ mở được và có nút Đăng nhập', async ({ page }) => {
  const base = process.env.BASE_URL || 'http://localhost:5142';
  await page.goto(base + '/');

  // Title/heading trang chủ (đổi selector nếu khác)
  await expect(page.getByRole('heading', { name: /HỆ THỐNG QUẢN LÝ SINH VIÊN/i })).toBeVisible();

  // Nút Đăng nhập hiện
  await expect(page.getByRole('button', { name: /Đăng nhập/i })).toBeVisible();
});

test('TC2_Đi tới trang đăng nhập khi bấm Đăng nhập', async ({ page }) => {
  const base = process.env.BASE_URL || 'http://localhost:5142';
  await page.goto(base + '/');
  await page.getByRole('button', { name: /Đăng nhập/i }).click();

  // Kiểm tra url hoặc 1 phần tử đặc trưng trang login
  await expect(page).toHaveURL(/login/i);
});
