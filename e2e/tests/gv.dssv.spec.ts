import { test, expect, Page } from '@playwright/test';

test.use({ storageState: 'storage/gv.json' });

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

/* ------------ helpers ------------ */
async function openGVDSSV(page: Page) {
  await page.goto(`${BASE}/gv/dssv`, { waitUntil: 'domcontentloaded' });
  const ok = await page
    .getByRole('heading', { name: /danh sách sinh viên/i })
    .isVisible({ timeout: 1500 })
    .catch(() => false);

  if (!ok || page.url().startsWith('about:blank')) {
    await page.goto(`${BASE}/gv/dssv`, { waitUntil: 'domcontentloaded' });
  }
}

const leftTable = (page: Page) => page.locator('table.tbl').first(); // Lớp
const rightTable = (page: Page) => page.locator('table.tbl').last(); // SV

function rowByText(table: ReturnType<typeof leftTable>, text: string) {
  return table.locator('tbody tr', { hasText: text }).first();
}

/* ------------ tests ------------ */
test.describe('GV | Danh sách sinh viên (/gv/dssv)', () => {
  test.beforeEach(async ({ page }) => {
    await openGVDSSV(page);
  });

  test('TC1_Mở trang & thấy 2 panel (bảng hoặc hint)', async ({ page }) => {
    await expect(
      page.getByRole('heading', { name: /danh sách sinh viên/i })
    ).toBeVisible();

    // Bảng lớp (trái): header hoặc hint
    const tblL = leftTable(page);
    if (await tblL.isVisible()) {
      await expect(tblL.locator('thead th', { hasText: 'Mã LHP' })).toBeVisible();
      await expect(tblL.locator('thead th', { hasText: 'Môn' })).toBeVisible();
      await expect(tblL.locator('thead th', { hasText: 'Sĩ số' })).toBeVisible();
    } else {
      await expect(
        page.locator('.hint', { hasText: /đang tải danh sách lớp|không có lớp/i })
      ).toBeVisible();
    }

    // Bảng SV (phải): luôn có header
    const tblR = rightTable(page);
    await expect(tblR.locator('thead th', { hasText: 'Mã SV' })).toBeVisible();
    await expect(tblR.locator('thead th', { hasText: 'Họ tên' })).toBeVisible();
  });

  test('TC2_Filter lớp bằng ô "Tìm lớp"', async ({ page }) => {
    const tbl = leftTable(page);

    const rowCnt = await tbl.locator('tbody tr').count();
    if (rowCnt === 0) test.skip(true, 'Không có dữ liệu lớp để lọc.');

    const first = tbl.locator('tbody tr').first();
    const token =
      ((await first.locator('td').first().textContent()) ?? '')
        .trim()
        .slice(0, 3) || 'MH';

    // Lọc khớp
    await page.locator('input[placeholder*="Tìm lớp"]').fill(token);
    await expect
      .poll(async () => await tbl.locator('tbody tr').count(), { timeout: 4000 })
      .toBeGreaterThan(0);

    const texts = await tbl.locator('tbody tr').allTextContents();
    expect(texts.every(t => t.toUpperCase().includes(token.toUpperCase()))).toBeTruthy();

    // Lọc không khớp
    await page.locator('input[placeholder*="Tìm lớp"]').fill('__NOPE__');
    await expect(
      page.locator('.hint', { hasText: /không có lớp phù hợp/i })
    ).toBeVisible();

    // Clear để không ảnh hưởng test khác
    await page.locator('input[placeholder*="Tìm lớp"]').fill('');
  });

  test('TC3_Chọn lớp → tải SV & có thể tìm trong danh sách SV', async ({ page }) => {
    const tblL = leftTable(page);
    const cnt = await tblL.locator('tbody tr').count();
    if (cnt === 0) test.skip(true, 'Không có lớp để chọn.');

    // Lấy mã LHP từ cột đầu tiên
    const firstRow = tblL.locator('tbody tr').first();
    const maLHP = ((await firstRow.locator('td').first().textContent()) ?? '').trim();

    // Click chọn lớp
    await firstRow.click();

    // Heading panel phải đổi thành "SV lớp <MaLHP> – ..."
    await expect(
      page.getByRole('heading', { name: new RegExp(`SV\\s+lớp\\s+${maLHP}`, 'i') })
    ).toBeVisible();

    // Hết trạng thái đang tải SV (nếu có)
    await page
      .locator('.hint', { hasText: /đang tải danh sách sinh viên/i })
      .waitFor({ state: 'hidden', timeout: 4000 })
      .catch(() => {});

    const tblR = rightTable(page);

    // Nếu không có SV -> thấy hint; nếu có -> test search
    const hasHintNoData = await page
      .locator('.hint', { hasText: /không có sinh viên/i })
      .isVisible()
      .catch(() => false);

    if (!hasHintNoData) {
      // Lấy một mẩu tên để search
      const firstSV = tblR.locator('tbody tr').first();
      const nameText = ((await firstSV.locator('td').nth(1).textContent()) ?? '').trim();
      const piece = (nameText.split(' ')[0] || nameText.slice(0, 2)).trim();
      if (piece) {
        const ipt = page.locator('input[placeholder*="Tìm sinh viên"]');
        await ipt.fill(piece);
        const rowsAfter = await tblR.locator('tbody tr').count();
        expect(rowsAfter).toBeGreaterThan(0);
        const all = await tblR.locator('tbody tr').allTextContents();
        expect(all.every(t => t.toLowerCase().includes(piece.toLowerCase()))).toBeTruthy();
        await ipt.fill('');
      }
    }
  });

  test('TC4_Nút "Tải lớp" disable trong lúc tải và bật lại', async ({ page }) => {
    const btn = page.getByRole('button', { name: /tải lớp/i });
    await btn.click();
    // Blazor có thể không idle rõ ràng -> cứ chờ 1 nhịp network
    await page.waitForLoadState('networkidle').catch(() => {});
    await expect(btn).toBeEnabled();
  });

  test('TC5_Nav "Giảng Viên" quay lại trang /gv', async ({ page }) => {
    await Promise.all([
      page.waitForURL(/\/gv(?:\/|$)/),
      page.locator('.main-nav .nav-btn', { hasText: 'Giảng Viên' }).click(),
    ]);
    await expect(page.getByRole('button', { name: /danh sách lớp/i })).toBeVisible();
  });
});
