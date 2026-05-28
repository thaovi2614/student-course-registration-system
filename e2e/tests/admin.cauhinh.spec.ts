
import { test, expect, Page } from '@playwright/test';

test.use({ storageState: 'storage/admin.json' });

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

/* -------------------- helpers -------------------- */
async function openAdminCauHinh(page: Page) {
  await page.goto(`${BASE}/admin/cauhinh`, { waitUntil: 'domcontentloaded' });
  const ok = await page.getByRole('heading', { name: /cấu hình đăng ký/i })
    .isVisible({ timeout: 1500 })
    .catch(() => false);
  if (!ok || page.url().startsWith('about:blank')) {
    await page.goto(`${BASE}/admin/cauhinh`, { waitUntil: 'domcontentloaded' });
  }
}

// 2 input datetime-local (Start, End)
const startInput = (p: Page) => p.locator('input[type="datetime-local"]').first();
const endInput   = (p: Page) => p.locator('input[type="datetime-local"]').nth(1);

// các nút
const saveBtn  = (p: Page) => p.getByRole('button', { name: /lưu cấu hình/i });
const loadBtn  = (p: Page) => p.getByRole('button', { name: /tải cấu hình/i });
const resetBtn = (p: Page) => p.getByRole('button', { name: /đặt lại mặc định/i });

// format “yyyy-MM-ddTHH:mm” cho <input type="datetime-local">
function fmt(dt: Date) {
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${dt.getFullYear()}-${pad(dt.getMonth() + 1)}-${pad(dt.getDate())}T${pad(dt.getHours())}:${pad(dt.getMinutes())}`;
}
function plusHours(iso: string, h: number) {
  const d = new Date(iso);
  d.setHours(d.getHours() + h);
  return fmt(d);
}

/* -------------------- TESTS -------------------- */
test.describe('ADMIN | Cấu hình đăng ký (/admin/cauhinh)', () => {
  test.beforeEach(async ({ page }) => {
    await openAdminCauHinh(page);
  });

  test('TC1_Mở trang: thấy heading + 2 input datetime + các nút hành động', async ({ page }) => {
    await expect(page.getByRole('heading', { name: /cấu hình đăng ký/i })).toBeVisible();
    await expect(startInput(page)).toBeVisible();
    await expect(endInput(page)).toBeVisible();
    await expect(loadBtn(page)).toBeVisible();
    await expect(saveBtn(page)).toBeVisible();
    await expect(resetBtn(page)).toBeVisible();
  });


  test('TC2_Set End = Start (không hợp lệ) -> Save phải disable (không cần rely vào .err-note)', async ({ page }) => {
    const s = await startInput(page).inputValue();
    // đặt End = Start -> phạm rule "End phải sau Start"
    await endInput(page).fill(s);

    // Save phải bị disable
    await expect(saveBtn(page)).toBeDisabled();

    // Sửa lại End = Start + 2h -> hợp lệ -> Save enable
    const okEnd = plusHours(s, 2);
    await endInput(page).fill(okEnd);

    // chờ re-render
    await expect(saveBtn(page)).toBeEnabled();
    // bonus: nếu có hiển thị note lỗi thì phải biến mất
    await expect(page.locator('.err-note')).toHaveCount(0);
  });

  test('TC3_Lưu cấu hình OK -> hiện alert .ok', async ({ page }) => {
    // đảm bảo khoảng hợp lệ: End = Start + 2h
    const s = await startInput(page).inputValue();
    const endOk = plusHours(s, 2);
    await endInput(page).fill(endOk);
    await expect(saveBtn(page)).toBeEnabled();

    await saveBtn(page).click();

    // Trang hiển thị <div class="alert ok">💾 Đã lưu cấu hình.</div>
    const alertOk = page.locator('.alert.ok', { hasText: /đã lưu cấu hình/i });
    await expect(alertOk).toBeVisible({ timeout: 5000 });
  });

  test('TC4_"Đặt lại mặc định" cập nhật 2 input & Save enable', async ({ page }) => {
    // click reset
    await resetBtn(page).click();

    // 2 input phải có giá trị (không rỗng) và Save enable
    await expect(startInput(page)).toHaveValue(/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/);
    await expect(endInput(page)).toHaveValue(/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/);
    await expect(saveBtn(page)).toBeEnabled();
  });
});
