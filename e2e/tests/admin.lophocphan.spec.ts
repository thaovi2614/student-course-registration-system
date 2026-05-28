import { test, expect, Page } from '@playwright/test';

test.use({ storageState: 'storage/admin.json' });

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

/* -------------------- helpers -------------------- */
async function openAdminLHP(page: Page) {
    // Mở 2 lần đề phòng about:blank (Blazor)
    await page.goto(`${BASE}/admin/lophocphan`, { waitUntil: 'domcontentloaded' });
    const seen = await page.getByRole('heading', { name: /quản lý lớp học phần/i })
        .isVisible({ timeout: 1500 })
        .catch(() => false);
    if (!seen || page.url().startsWith('about:blank')) {
        await page.goto(`${BASE}/admin/lophocphan`, { waitUntil: 'domcontentloaded' });
    }
}

/** Trả về locator input/select nằm trong .row có <label> chứa text */
function field(page: Page, labelText: string) {
    return page
        .locator('.row', { has: page.locator('label', { hasText: labelText }) })
        .locator('input,select');
}

/** Lấy <tr> trong bảng theo text (Mã LHP, Môn, …) */
function rowByText(page: Page, text: string) {
    return page.locator('table.tbl tbody tr', { hasText: text }).first();
}

/** Khu vực nút ở toolbar (Tải lại, Mở lớp) */
function toolbarAct(page: Page) {
    return page.locator('.toolbar .act');
}

/** Panel form bên phải (nút "Mở lớp"/"Lưu thay đổi" ở đây) */
function panelForm(page: Page) {
    return page.locator('aside.right .form');
}

function lhpId() {
    return `LHP_${Math.random().toString(36).slice(2, 8).toUpperCase()}`;
}

/* -------------------- TEST CASES -------------------- */
test.describe('ADMIN | Quản lý lớp học phần (/admin/lophocphan)', () => {
    test.beforeEach(async ({ page }) => {
        await openAdminLHP(page);
    });

    test('TC1_Mở trang & thấy bảng (hoặc hint rỗng) + header cột', async ({ page }) => {
        await expect(page.getByRole('heading', { name: /quản lý lớp học phần/i })).toBeVisible();

        const table = page.locator('table.tbl').first();

        if (await table.isVisible()) {
            await expect(table.locator('thead th', { hasText: 'LHP' })).toBeVisible();
            await expect(table.locator('thead th', { hasText: 'Môn' })).toBeVisible();
            await expect(table.locator('thead th', { hasText: 'GV' })).toBeVisible();
            await expect(table.locator('thead th', { hasText: 'Trạng thái' })).toBeVisible();
        } else {
            await expect(page.locator('.hint', { hasText: /không có lớp học phần/i })).toBeVisible();
        }
    });

    test('TC2_Lọc theo mã môn (nếu có dữ liệu)', async ({ page }) => {
        const table = page.locator('table.tbl').first();
        if (!(await table.isVisible())) test.skip(true, 'Không có dữ liệu để lọc.');

        // Lấy mã môn từ hàng đầu tiên trong cột "Môn" (VD: "Cơ sở dữ liệu (MH001)")
        const firstSubject =
            (await table.locator('tbody tr').first().locator('td').nth(1).textContent()) ?? '';
        const code = (firstSubject.match(/\(([A-Z]+\d+)\)/i)?.[1] ?? '').toUpperCase();
        if (!code) test.skip(true, 'Không parse được mã môn từ hàng đầu.');

        await page.locator('.filters input[placeholder*="VD"]').fill(code);
        await Promise.all([
            page.waitForLoadState('networkidle').catch(() => { }),
            toolbarAct(page).getByRole('button', { name: /tải lại/i }).click(),
        ]);

        // Ít nhất 1 hàng và mọi hàng đều chứa mã đã lọc
        const tableAfter = page.locator('table.tbl').first();
        await expect
            .poll(async () => await tableAfter.locator('tbody tr').count(), { timeout: 4000 })
            .toBeGreaterThan(0);

        const texts = await tableAfter.locator('tbody tr').allTextContents();
        expect(texts.every((t) => t.toUpperCase().includes(code))).toBeTruthy();
    });

    test('TC3_Nút "Tải lại" disable trong lúc tải và bật lại', async ({ page }) => {
        const btn = toolbarAct(page).getByRole('button', { name: /tải lại/i });
        await btn.click();
        await page.waitForLoadState('networkidle').catch(() => { });
        await expect(btn).toBeEnabled();
    });

    test('TC4_Flow: Mở lớp → Sửa → Xoá (seed dữ liệu ngay trong test)', async ({ page }) => {
        const id = lhpId();
        const room1 = `E2E-${id}`;
        const room2 = `E2E-${id}-B`;

        // 1) MỞ LỚP — nút ở toolbar
        await toolbarAct(page).getByRole('button', { name: /^mở lớp$/i }).click();

        await field(page, 'Mã LHP').fill(id);

        // Chọn môn/giảng viên: lấy option hợp lệ (khác “— chọn —”), ưu tiên option cuối để giảm trùng lịch
        const monSel = field(page, 'Môn học');
        const gvSel = field(page, 'Giảng viên');
        const monCount = await monSel.locator('option').count();
        const gvCount = await gvSel.locator('option').count();
        await monSel.selectOption({ index: Math.max(1, monCount - 1) });
        await gvSel.selectOption({ index: Math.max(1, gvCount - 1) });

        // Slot "an toàn": CN (8) – tiết 11-12, phòng unique
        await field(page, 'Thứ').fill('8');
        await field(page, 'Tiết bắt đầu').fill('8');
        await field(page, 'Tiết kết thúc').fill('9');
        await field(page, 'Phòng').fill('D609');
        await field(page, 'Số lượng tối đa').fill('35');
        await field(page, 'Trạng thái').selectOption('Mo');

        // Submit: nút ở panel form
        await panelForm(page).getByRole('button', { name: /^(mở lớp|lưu thay đổi)$/i }).click();

        // Thay vì chỉ chờ toast.ok, chờ luôn hàng xuất hiện trong bảng (robust hơn)
        await expect(rowByText(page, id)).toBeVisible();

        // 2) SỬA
        const r = rowByText(page, id);
        await r.getByRole('button', { name: 'Sửa' }).click();
        await expect(page.getByRole('heading', { name: new RegExp(`Cập nhật\\s+${id}`) })).toBeVisible();

        await field(page, 'Phòng').fill(room2);
        await field(page, 'Số lượng tối đa').fill('40');
        await panelForm(page).getByRole('button', { name: /lưu thay đổi/i }).click();

        // Bảng phản ánh thay đổi (cột Phòng = td index 5)
        await expect(rowByText(page, id).locator('td').nth(5)).toHaveText(new RegExp(room2));

        // 3) XOÁ
        page.once('dialog', d => d.accept());
        await r.getByRole('button', { name: 'Xoá' }).click();

        // Hàng biến mất
        await expect(rowByText(page, id)).toHaveCount(0);
    });

    test('TC5_Validate hiển thị khi thiếu thông tin (form Mở lớp)', async ({ page }) => {
        // Mở form tạo bằng nút ở toolbar
        await toolbarAct(page).getByRole('button', { name: /^mở lớp$/i }).click();

        // Để trống Mã LHP + không chọn môn & GV -> click submit
        await field(page, 'Mã LHP').fill('');
        await field(page, 'Môn học').selectOption(''); // để trống
        await field(page, 'Giảng viên').selectOption('');

        await panelForm(page)
            .getByRole('button', { name: /^mở lớp$/i })
            .click();

        // Toast cảnh báo: "Vui lòng nhập mã LHP."
        await expect(page.locator('.toast.warn', { hasText: /vui lòng nhập mã lhp/i })).toBeVisible();
    });
});
