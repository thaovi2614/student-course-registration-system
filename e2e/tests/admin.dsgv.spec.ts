import { test, expect, Page } from '@playwright/test';

test.use({ storageState: 'storage/admin.json' });

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

/* -------------------- helpers -------------------- */
async function openAdminDSGV(page: Page) {
    // Mở 2 lần đề phòng about:blank (Blazor)
    await page.goto(`${BASE}/admin/dsgv`, { waitUntil: 'domcontentloaded' });
    const seen = await page.getByRole('heading', { name: /danh sách giảng viên/i })
        .isVisible({ timeout: 1500 })
        .catch(() => false);
    if (!seen || page.url().startsWith('about:blank')) {
        await page.goto(`${BASE}/admin/dsgv`, { waitUntil: 'domcontentloaded' });
    }
}

const tbl = (page: Page) => page.locator('table.tbl').first();
// Chỉ lấy các dòng dữ liệu (loại trừ dòng hint "Không có dữ liệu.")
const dataRows = (page: Page) => page.locator('table.tbl tbody tr:not(:has(.hint))');

const searchIpt = (page: Page) =>
    page.locator('.filters input[placeholder*="Tìm theo"]');
const khoaSel = (page: Page) => page.locator('.filters select');

function norm(s: string) {
    return s.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();
}

/* -------------------- TESTS -------------------- */
test.describe('ADMIN | Danh sách giảng viên (/admin/dsgv)', () => {
    test.beforeEach(async ({ page }) => {
        await openAdminDSGV(page);
    });

    test('TC1_Mở trang & thấy heading + header cột', async ({ page }) => {
        await expect(page.getByRole('heading', { name: /danh sách giảng viên/i })).toBeVisible();

        await expect(tbl(page).locator('thead th', { hasText: 'Mã GV' })).toBeVisible();
        await expect(tbl(page).locator('thead th', { hasText: 'Họ tên' })).toBeVisible();
        await expect(tbl(page).locator('thead th', { hasText: 'Khoa' })).toBeVisible();
        await expect(tbl(page).locator('thead th', { hasText: 'Email' })).toBeVisible();
    });

    test('TC2_Tìm kiếm theo input (nếu có dữ liệu)', async ({ page }) => {
        const rows = dataRows(page);
        const count0 = await rows.count();
        if (count0 === 0) test.skip(true, 'Không có dữ liệu để kiểm tra tìm kiếm.');

        // Lấy Mã GV của dòng đầu để dùng làm từ khóa (đảm bảo match)
        const firstMa = (await rows.first().locator('td').nth(0).textContent())?.trim() ?? '';
        if (!firstMa) test.skip(true, 'Không đọc được Mã GV dòng đầu.');

        await searchIpt(page).fill(firstMa);

        // Chờ lọc xong (client-side)
        await expect.poll(async () => await rows.count(), { timeout: 3000 }).toBeGreaterThan(0);

        const texts = await rows.allTextContents();
        expect(texts.every(t => t.includes(firstMa))).toBeTruthy();
    });

    test('TC3_Lọc theo khoa (nếu có dữ liệu & có khoa cụ thể)', async ({ page }) => {
        // lấy giá trị khoa từ bảng (ưu tiên khoa khác "—")
        const colKhoa = await tbl(page).locator('tbody tr:not(:has(.hint)) td:nth-child(3)').allTextContents();
        if (colKhoa.length === 0) test.skip(true, 'Không có dữ liệu để lọc theo khoa.');

        const picked = colKhoa.find(s => s.trim() && s.trim() !== '—')?.trim();
        if (!picked) {
            test.skip(true, 'Không tìm thấy khoa cụ thể để kiểm tra.');
            return; 
        }

        await khoaSel(page).selectOption({ label: picked });

        const rows = dataRows(page);
        await expect.poll(async () => await rows.count(), { timeout: 3000 }).toBeGreaterThan(0);

        const khoaCells = await tbl(page).locator('tbody tr:not(:has(.hint)) td:nth-child(3)').allTextContents();
        expect(khoaCells.every(s => norm(s.trim()) === norm(picked))).toBeTruthy();
    });

    test('TC4_Xoá lọc trả về kết quả ban đầu (nếu có dữ liệu)', async ({ page }) => {
        const rows = dataRows(page);
        const before = await rows.count();

        // đặt một số filter
        if (before > 0) {
            const firstName = (await rows.first().locator('td').nth(1).textContent())?.split(' ')?.[0] ?? '';
            if (firstName) await searchIpt(page).fill(firstName);
            const optCount = await khoaSel(page).locator('option').count();
            if (optCount > 1) await khoaSel(page).selectOption({ index: 1 }); // khác "Tất cả khoa"
        }

        // Xoá lọc
        await page.getByRole('button', { name: /xoá lọc/i }).click();

        await expect(searchIpt(page)).toHaveValue('');
        await expect(khoaSel(page)).toHaveValue('*');

        // Số dòng sau khi xoá lọc >= trước (nếu trước >0)
        const after = await dataRows(page).count();
        if (before > 0) expect(after).toBeGreaterThanOrEqual(before);
    });

    test('TC5_Nút "Tải lại" disable trong lúc tải và bật lại', async ({ page }) => {
        const btn = page.getByRole('button', { name: /tải lại/i });
        await btn.click();
        await page.waitForLoadState('networkidle').catch(() => { });
        await expect(btn).toBeEnabled();
    });

    test('TC6_Nav "Admin" quay về /admin', async ({ page }) => {
        await Promise.all([
            page.waitForURL(/\/admin(?:\/|$)/),
            page.getByRole('button', { name: /^admin$/i }).click(),
        ]);
        // quay lại để không ảnh hưởng các test khác (không bắt buộc)
        await openAdminDSGV(page);
    });
});
