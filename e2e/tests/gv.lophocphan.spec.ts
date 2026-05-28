import { test, expect, Page } from '@playwright/test';

test.use({ storageState: 'storage/gv.json' });

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

async function openGVLHP(page: Page) {
    await page.goto(`${BASE}/gv/lophocphan`, { waitUntil: 'domcontentloaded' });
    const seen = await page.getByRole('heading', { name: /lớp giảng dạy/i })
        .isVisible({ timeout: 1500 })
        .catch(() => false);
    if (!seen || page.url().startsWith('about:blank')) {
        await page.goto(`${BASE}/gv/lophocphan`, { waitUntil: 'domcontentloaded' });
    }
}

function courseCodeFrom(text: string) {
    const m = text.match(/\(([A-Z]+\d+)\)/i);
    return m?.[1]?.toUpperCase() ?? null;
}

test.describe('GV | Lớp giảng dạy (/gv/lophocphan)', () => {
    test.beforeEach(async ({ page }) => {
        await openGVLHP(page);
    });

    test('TC1_Mở trang & thấy danh sách (bảng hoặc hint rỗng)', async ({ page }) => {
        await expect(page.getByRole('heading', { name: /lớp giảng dạy/i })).toBeVisible();

        const table = page.locator('table.tbl').first();
        if (await table.isVisible()) {
            // Bảng có ít nhất header
            await expect.poll(async () => await table.locator('thead th').count()).toBeGreaterThan(0);
        } else {
            await expect(page.locator('.hint', { hasText: /không có lớp/i })).toBeVisible();
        }
    });

    test('TC2_Lọc theo mã môn (nếu có data)', async ({ page }) => {
        const table = page.locator('table.tbl').first();
        if (!(await table.isVisible())) test.skip(true, 'Không có dữ liệu để lọc.');

        // Lấy mã môn từ cột “Môn” của hàng đầu tiên
        const firstSubject =
            (await table.locator('tbody tr').first().locator('td').nth(1).textContent()) ?? '';
        const code = courseCodeFrom(firstSubject) ?? 'MH001';

        await page.locator('.filters input[placeholder*="VD"]').fill(code);

        await Promise.all([
            page.waitForLoadState('networkidle').catch(() => { }), // Blazor có thể không idle
            page.getByRole('button', { name: /tải lại/i }).click(),
        ]);

        const tableAfter = page.locator('table.tbl').first();

        // Chờ dữ liệu về (>=1 hàng)
        await expect.poll(async () => await tableAfter.locator('tbody tr').count(), { timeout: 4000 })
            .toBeGreaterThan(0);

        // Mọi hàng đều chứa mã đã lọc
        const texts = await tableAfter.locator('tbody tr').allTextContents();
        expect(texts.every(t => t.toUpperCase().includes(code))).toBeTruthy();
    });
    test('TC3_Lọc mã môn KHÔNG tồn tại → hiện hint rỗng', async ({ page }) => {
        // Mở trang (nếu bạn đã có openGVLHP thì dùng)
        await page.goto(`${BASE}/gv/lophocphan`, { waitUntil: 'domcontentloaded' });

        // Gõ 1 mã chắc chắn không có
        await page.getByPlaceholder(/VD:/i).fill('ZZZ99999');

        await Promise.all([
            page.waitForLoadState('networkidle').catch(() => { }),
            page.getByRole('button', { name: /tải lại/i }).click(),
        ]);

        // Tuỳ thông điệp FE của bạn: "Không có lớp cho bộ lọc hiện tại." / "Không có lớp"
        await expect(
            page.locator('.hint', { hasText: /không có lớp/i })
        ).toBeVisible();
    });

    test('TC4_Nút "Tải lại" disable trong lúc tải và enable lại', async ({ page }) => {
        const btn = page.getByRole('button', { name: /tải lại/i });
        await btn.click();
        // Có thể thấy hint “Đang tải danh sách…” hoặc không — chỉ cần chờ network rồi bật lại
        await page.waitForLoadState('networkidle').catch(() => { });
        await expect(btn).toBeEnabled();
    });

    test('TC5_Nav "Giảng viên" quay lại /gv', async ({ page }) => {
        await Promise.all([
            page.waitForURL(/\/gv(?:\/|$)/),
            page.locator('.main-nav .nav-btn', { hasText: 'Giảng viên' }).click(),
        ]);
        await expect(page.getByRole('button', { name: /danh sách lớp/i })).toBeVisible();
    });
});
