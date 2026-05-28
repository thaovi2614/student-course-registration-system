import { test, expect, Page } from '@playwright/test';

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

/* ============ helpers ============ */
async function openLogin(page: Page) {
    await page.goto(`${BASE}/login`, { waitUntil: 'domcontentloaded' });
    const seen = await page.getByRole('heading', { name: /đăng nhập/i })
        .isVisible({ timeout: 1500 })
        .catch(() => false);
    if (!seen || page.url().startsWith('about:blank')) {
        await page.goto(`${BASE}/login`, { waitUntil: 'domcontentloaded' });
    }
}

const uInput = (page: Page) => page.getByPlaceholder(/MaSV\s*\/\s*MaGV\s*\/\s*Email/i);
const pInput = (page: Page) => page.getByPlaceholder(/Mật khẩu/i);
const loginBtn = (page: Page) => page.getByRole('button', { name: /^đăng nhập$/i });
const eyeBtn = (page: Page) => page.locator('.pwd-wrap .eye');
const errAlert = (page: Page) => page.locator('p.err[role="alert"]');

/* ============ TESTS ============ */
test.describe('AUTH | /login', () => {
    test.beforeEach(async ({ page }) => {
        await openLogin(page);
    });

    test('TC1_Tải trang & thấy UI cơ bản', async ({ page }) => {
        await expect(page.getByRole('heading', { name: /đăng nhập/i })).toBeVisible();
        await expect(uInput(page)).toBeVisible();
        await expect(pInput(page)).toBeVisible();
        await expect(loginBtn(page)).toBeVisible();
        // Header nav có “Giới thiệu”, “Trang chủ”, “Đăng nhập” (disabled)
        await expect(page.getByRole('button', { name: /giới thiệu/i })).toBeVisible();
        await expect(page.getByRole('button', { name: /trang chủ/i })).toBeVisible();
        await expect(page.getByRole('button', { name: /đăng nhập/i })).toBeDisabled();
    });

    test('TC2_Validate: để trống -> hiện cảnh báo', async ({ page }) => {
        await loginBtn(page).click();
        await expect(errAlert(page)).toHaveText(/vui lòng nhập đầy đủ/i);

        // Nhập user nhưng trống password + Enter cũng hiện cảnh báo
        await uInput(page).fill('someone@ou.edu.vn');
        await uInput(page).press('Enter');
        await expect(errAlert(page)).toHaveText(/vui lòng nhập đầy đủ/i);
    });

    test('TC3_Toggle "Hiện/Ẩn" mật khẩu', async ({ page }) => {
        // Mặc định type=password
        await expect(pInput(page)).toHaveAttribute('type', 'password');

        await eyeBtn(page).click();
        await expect(pInput(page)).toHaveAttribute('type', 'text');

        await eyeBtn(page).click();
        await expect(pInput(page)).toHaveAttribute('type', 'password');
    });

    test('TC4_Nhấn Đăng nhập -> chuyển trạng thái bận (spinner) rồi trả về bình thường khi lỗi', async ({ page }) => {
        await uInput(page).fill('wrong@ou.edu.vn');
        await pInput(page).fill('sai-mk');
        await loginBtn(page).click();

        // Trong khi gọi API: có spinner & nút có thể bị disable ngắn hạn
        const spinner = page.locator('.spn');
        await expect(spinner).toBeVisible({ timeout: 1500 }).catch(() => { /* có thể rất nhanh */ });

        // Sau đó hiện lỗi và enable lại
        await expect(errAlert(page)).toBeVisible({ timeout: 5000 });
        await expect(loginBtn(page)).toBeEnabled();
    });

    // ====== Các ca “đăng nhập thành công” chạy có điều kiện theo ENV ======
    // Đặt biến môi trường trước khi chạy test:
    // E2E_ADMIN_USER / E2E_ADMIN_PASS
    // E2E_GV_USER / E2E_GV_PASS
    // E2E_SV_USER / E2E_SV_PASS

    test('TC5_Đăng nhập thành công (Admin) → điều hướng /admin', async ({ page }) => {
        const user = process.env.E2E_ADMIN_USER ?? '';
        const pass = process.env.E2E_ADMIN_PASS ?? '';
        test.skip(user === '' || pass === '', 'Thiếu E2E_ADMIN_USER/E2E_ADMIN_PASS');

        await uInput(page).fill(user);
        await pInput(page).fill(pass);
        await Promise.all([
            page.waitForURL(/\/admin(?:\/|$)/),
            loginBtn(page).click(),
        ]);
        // Dọn state cho test khác (xóa token) rồi quay lại login
        await page.evaluate(() => localStorage.clear());
        await openLogin(page);
    });

    test('TC6_Đăng nhập thành công (Giảng viên) → điều hướng /gv', async ({ page }) => {
        const gvUser = process.env.E2E_GV_USER ?? '';
        const gvPass = process.env.E2E_GV_PASS ?? '';
        test.skip(gvUser === '' || gvPass === '', 'Thiếu E2E_GV_USER/E2E_GV_PASS');

        await uInput(page).fill(gvUser);
        await pInput(page).fill(gvPass);
        await Promise.all([
            page.waitForURL(/\/gv(?:\/|$)/),
            loginBtn(page).click(),
        ]);

        await page.evaluate(() => localStorage.clear());
        await openLogin(page);
    });

    test('TC7_Đăng nhập thành công (Sinh viên) → điều hướng /sv', async ({ page }) => {
        const svUser = process.env.E2E_SV_USER ?? '';
        const svPass = process.env.E2E_SV_PASS ?? '';
        test.skip(svUser === '' || svPass === '', 'Thiếu E2E_SV_USER/E2E_SV_PASS');

        await uInput(page).fill(svUser);
        await pInput(page).fill(svPass);
        await Promise.all([
            page.waitForURL(/\/sv(?:\/|$)/),
            loginBtn(page).click(),
        ]);

        await page.evaluate(() => localStorage.clear());
        await openLogin(page);
    });

});
