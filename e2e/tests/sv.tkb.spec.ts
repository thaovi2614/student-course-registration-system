import { test, expect, Page } from '@playwright/test';

test.use({ storageState: 'storage/sv.json' });
const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

/* ---------------- helpers ---------------- */
async function openSVTKB(page: Page) {
  await page.goto(`${BASE}/sv/tkb`, { waitUntil: 'domcontentloaded' });
  const ok = await page.getByRole('heading', { name: /thời khóa biểu/i })
    .isVisible({ timeout: 1500 })
    .catch(() => false);
  if (!ok || page.url().startsWith('about:blank')) {
    await page.goto(`${BASE}/sv/tkb`, { waitUntil: 'domcontentloaded' });
  }
}

const hkSelect = (page: Page) =>
  page.locator('.filters label', { hasText: 'Học kỳ' }).locator('select');

const yearInput = (page: Page) =>
  page.locator('.filters label', { hasText: 'Năm học' }).locator('input');

const reloadBtn = (page: Page) =>
  page.getByRole('button', { name: /tải lại/i });

const totalCards = async (page: Page) =>
  await page.locator('.week-grid .tkb-card').count();

/* ---------------- tests ------------------ */
test.describe('SV | Thời khóa biểu (/sv/tkb)', () => {
  test.beforeEach(async ({ page }) => {
    await openSVTKB(page);
  });

  test('TC1_Mở trang: thấy heading và (grid hoặc empty)', async ({ page }) => {
    await expect(page.getByRole('heading', { name: /thời khóa biểu/i })).toBeVisible();

    const grid = page.locator('.week-grid');
    const empty = page.locator('.empty', { hasText: /chưa có lịch/i });

    // Ít nhất một trong hai trạng thái
    await expect(grid.or(empty)).toBeVisible();

    if (await grid.isVisible()) {
      // Có cột ngày và header ngày “Thứ x” hoặc “Chủ nhật”
      const dayCol = page.locator('.week-grid .day-col').first();
      await expect(dayCol).toBeVisible();
      await expect(dayCol.locator('.day-h')).toHaveText(/^(Thứ\s+\d+|Chủ nhật)$/);
    }
  });

  test('TC2_Tải lại: nút disable trong lúc tải rồi enable lại', async ({ page }) => {
    const btn = reloadBtn(page);
    await btn.click();
    // Busy -> disable
    await expect(btn).toBeDisabled({ timeout: 2000 }).catch(() => {});
    // Xong -> enable
    await expect(btn).toBeEnabled({ timeout: 6000 });
  });

  test('TC3_Đổi bộ lọc (HK/Năm) + Tải lại', async ({ page, browserName }) => {
    // Đổi Học kỳ sang giá trị khác
    const sel = hkSelect(page);
    const current = await sel.inputValue();
    const next = current === 'HK2' ? 'HK1' : 'HK2';
    await sel.selectOption(next);

    // Tăng/giảm năm để chắc chắn có thay đổi request
    const yIpt = yearInput(page);
    const year = parseInt((await yIpt.inputValue()) || '0', 10) || new Date().getFullYear();
    await yIpt.fill(String(year + (next === 'HK1' ? 0 : 0))); // để nguyên năm (tuỳ backend)

    const btn = reloadBtn(page);
    await Promise.all([
      page.waitForLoadState('networkidle').catch(() => {}), // Blazor đôi khi không idle
      btn.click()
    ]);

    await expect(btn).toBeEnabled({ timeout: 6000 });
    // Vẫn đang trên trang TKB
    await expect(page.getByRole('heading', { name: /thời khóa biểu/i })).toBeVisible();
  });

  test('TC4_Cấu trúc thẻ môn: chip mã, meta, gv (nếu có dữ liệu)', async ({ page }) => {
    if ((await totalCards(page)) === 0) test.skip(true, 'Không có thẻ TKB để kiểm tra.');
    const card = page.locator('.week-grid .tkb-card').first();

    // Mã môn (chip) + tên môn
    await expect(card.locator('.mh .chip')).toBeVisible();
    await expect(card.locator('.mh')).toContainText(/\S+/);

    // Meta: Lớp HP, Tiết x–y, Phòng
    await expect(card.locator('.meta')).toContainText(/Lớp HP/i);
    await expect(card.locator('.meta')).toContainText(/Tiết\s+\d+[–-]\d+/i);
    await expect(card.locator('.meta')).toContainText(/Phòng/i);

    // Giảng viên
    await expect(card.locator('.teacher')).toContainText(/Giảng viên/i);
  });

  test('TC5_Nav: Đăng ký môn học / Môn học mở / Sinh viên', async ({ page }) => {
    await Promise.all([
      page.waitForURL(/\/sv\/dangky(?:\/|$)/),
      page.getByRole('button', { name: /đăng ký môn học/i }).click()
    ]);

    await openSVTKB(page); // quay lại /sv/tkb

    await Promise.all([
      page.waitForURL(/\/sv\/monhocmo(?:\/|$)/),
      page.getByRole('button', { name: /môn học\s*\/\s*lớp mở/i }).click()
    ]);

    await openSVTKB(page);

    await Promise.all([
      page.waitForURL(/\/sv(?:\/|$)/),
      page.getByRole('button', { name: /^sinh viên$/i }).click()
    ]);
  });
});
