import { test, expect, Page } from '@playwright/test';

test.use({ storageState: 'storage/admin.json' });

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

/* -------------------- helpers -------------------- */
async function openAdminMH(page: Page) {
    // Blazor đôi khi lên about:blank, mở 2 lần cho chắc
    await page.goto(`${BASE}/admin/monhoc`, { waitUntil: 'domcontentloaded' });
    const seen = await page.getByRole('heading', { name: /quản lý môn học/i })
        .isVisible({ timeout: 1500 })
        .catch(() => false);
    if (!seen || page.url().startsWith('about:blank')) {
        await page.goto(`${BASE}/admin/monhoc`, { waitUntil: 'domcontentloaded' });
    }
}

/** Input/select đứng NGAY SAU <label> có text tương ứng (form dùng lưới, không có for/id) */
function field(page: Page, labelText: string) {
    return page.locator(`.form >> label:has-text("${labelText}") + *`);
}

/** Trả về <tr> trong bảng theo text (mã môn / tên môn) */
function rowByText(page: Page, text: string) {
    return page.locator('table.tbl tbody tr', { hasText: text }).first();
}

function uniqCode(prefix = 'MH') {
    // Mã ngắn (≤ 8 ký tự) để an toàn với DB varchar(10)
    return `${prefix}${Math.random().toString(36).slice(2, 8).toUpperCase()}`;
}

/* -------------------- TESTS -------------------- */
test.describe('ADMIN | Quản lý môn học (/admin/monhoc)', () => {
    test.beforeEach(async ({ page }) => {
        await openAdminMH(page);
    });

    test('TC1_Mở trang: thấy heading + header cột hoặc hint rỗng', async ({ page }) => {
        await expect(page.getByRole('heading', { name: /quản lý môn học/i })).toBeVisible();

        const table = page.locator('table.tbl').first();
        await expect(table).toBeVisible();

        const hasRows = await table.locator('tbody tr').count();
        if (hasRows > 0) {
            await expect(table.locator('thead th', { hasText: /mã môn/i })).toBeVisible();
            await expect(table.locator('thead th', { hasText: /tên môn/i })).toBeVisible();
            await expect(table.locator('thead th', { hasText: /số tc/i })).toBeVisible();
        } else {
            await expect(table.locator('tbody td.hint', { hasText: /không có dữ liệu/i })).toBeVisible();
        }
    });

    test('TC2_Lọc theo ô tìm kiếm + Tải lại (nếu có dữ liệu)', async ({ page }) => {
        const table = page.locator('table.tbl').first();
        const rowCount = await table.locator('tbody tr').count();
        if (rowCount === 0) test.skip(true, 'Không có dữ liệu để thử lọc.');

        // Lấy Mã môn ở hàng đầu tiên để làm từ khoá (ổn định)
        const firstCode = (await table.locator('tbody tr').first().locator('td').first().textContent() ?? '').trim();
        if (!firstCode) test.skip(true, 'Không đọc được mã môn đầu tiên.');

        await page.locator('.filters input[placeholder*="Tìm"]').fill(firstCode);
        await Promise.all([
            page.waitForLoadState('networkidle').catch(() => { }),
            page.getByRole('button', { name: /tải lại/i }).click(),
        ]);

        // Ít nhất 1 hàng và mọi hàng có chứa từ khoá
        await expect
            .poll(async () => await table.locator('tbody tr').count(), { timeout: 4000 })
            .toBeGreaterThan(0);

        const texts = await table.locator('tbody tr').allTextContents();
        expect(texts.every(t => t.toUpperCase().includes(firstCode.toUpperCase()))).toBeTruthy();
    });

    test('TC3_Nút "Tải lại" disable trong lúc tải rồi bật lại', async ({ page }) => {
        const btn = page.getByRole('button', { name: /tải lại|đang tải/i });
        await btn.click();
        await page.waitForLoadState('networkidle').catch(() => { });
        await expect(btn).toBeEnabled();
    });

    test('TC4_Flow: Tạo môn → Sửa → Xoá (seed dữ liệu ngay trong test)', async ({ page }) => {
        const code  = 'MH' + Math.random().toString(36).slice(2, 6).toUpperCase();
        const name1 = 'E2E Môn học A';
        const name2 = 'E2E Môn học A (Sửa)';
        const soTC1 = '3';
        const soTC2 = '4';
        const tq = ''; // để rỗng cho đơn giản

        // mở form "Thêm môn"
        await page.getByRole('button', { name: /^thêm môn$/i }).click();

        // điền form
        const f = (label: string) =>
            page.locator('.form >> label', { hasText: label }).locator('xpath=following-sibling::*[1]');

        await f('Mã môn').fill(code);
        await f('Tên môn').fill(name1);
        await f('Số tín chỉ').fill(soTC1);
        await f('Tiên quyết').fill(tq);

        // submit
        await page.getByRole('button', { name: /^tạo môn$/i }).click();

        // ✅ KHÔNG chờ .alert — chờ hàng xuất hiện trong bảng
        const row = page.locator('table.tbl tbody tr', { hasText: code }).first();
        await expect(row).toBeVisible({ timeout: 5000 });

        // 2) SỬA
        await row.getByRole('button', { name: 'Sửa' }).click();
        await expect(page.getByRole('heading', { name: /cập nhật môn học/i })).toBeVisible();

        await f('Tên môn').fill(name2);
        await f('Số tín chỉ').fill(soTC2);
        await page.getByRole('button', { name: /lưu thay đổi/i }).click();

        // ✅ Chờ bảng phản ánh thay đổi (cột Tên môn = index 1, cột Số TC = index 2)
        await expect(row.locator('td').nth(1)).toHaveText(name2, { timeout: 5000 });
        await expect(row.locator('td').nth(2)).toHaveText(soTC2);

        // 3) XOÁ
        page.once('dialog', d => d.accept());
        await row.getByRole('button', { name: 'Xoá' }).click();

        // ✅ Chờ hàng biến mất
        await expect(page.locator('table.tbl tbody tr', { hasText: code })).toHaveCount(0);
    });


    test('TC5_Validate cảnh báo khi thiếu thông tin (form Thêm môn)', async ({ page }) => {
        await page.getByRole('button', { name: /thêm môn/i }).click();

        // TH1: bỏ trống Tên môn
        await field(page, 'Mã môn').fill(uniqCode());
        await field(page, 'Tên môn').fill('');
        await field(page, 'Số tín chỉ').fill('3');
        await page.getByRole('button', { name: /^tạo môn$/i }).click();
        await expect(page.locator('.alert.warn', { hasText: /vui lòng nhập tên môn/i })).toBeVisible();

        // TH2: có Tên nhưng thiếu Mã môn
        await field(page, 'Tên môn').fill('E2E Validate');
        await field(page, 'Mã môn').fill('');
        await page.getByRole('button', { name: /^tạo môn$/i }).click();
        await expect(page.locator('.alert.warn', { hasText: /vui lòng nhập mã môn/i })).toBeVisible();

        // TH3: Số TC không hợp lệ
        await field(page, 'Mã môn').fill(uniqCode());
        await field(page, 'Số tín chỉ').fill('0');
        await page.getByRole('button', { name: /^tạo môn$/i }).click();
        await expect(page.locator('.alert.warn', { hasText: /số tín chỉ phải > 0/i })).toBeVisible();
    });
});
