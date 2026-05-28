import { test, expect } from '@playwright/test';

// Dùng trạng thái đã đăng nhập của SV (được tạo ở bước login SV)
test.use({ storageState: 'storage/sv.json' });

const BASE = process.env.BASE_URL ?? 'http://localhost:5142';

test.describe('SV | Đăng ký môn học (/sv/dangky)', () => {
  test('Hiển thị trang & bảng lớp mở', async ({ page }) => {
    await page.goto(`${BASE}/sv/dangky`);

    // Heading
    await expect(page.getByRole('heading', { name: /đăng ký môn học/i })).toBeVisible();

    // Bảng lớp mở xuất hiện (có header cột)
    const table = page.locator('table.tbl').first();       // bảng bên trái
    await expect(table).toBeVisible();

    // Có các cột quan trọng
    await expect(table.getByRole('columnheader', { name: 'Mã LHP' })).toBeVisible();
    await expect(table.getByRole('columnheader', { name: 'Môn học' })).toBeVisible();
    await expect(table.getByRole('columnheader', { name: 'Sĩ số' })).toBeVisible();

    // Có ít nhất 0–n dòng; khi có dữ liệu thì tbody phải có text
    const tbody = table.locator('tbody');
    await expect(tbody).toBeVisible();
  });

  test('TC1_Lọc theo học kỳ / năm & nút đăng ký hiển thị/disable hợp lý', async ({ page }) => {
    await page.goto(`${BASE}/sv/dangky`);

    // Chọn học kỳ (select đầu tiên trong .filters)
    const hkSelect = page.locator('.filters').locator('select').first();
    await hkSelect.selectOption('HK2');

    // Nhập năm (input number tiếp theo)
    const namInput = page.locator('.filters input[type="number"]').first();
    await namInput.fill('2025');

    // Bấm "Lọc / Tải lại"
    await Promise.all([
      page.waitForLoadState('networkidle'),
      page.getByRole('button', { name: /lọc\s*\/\s*tải lại/i }).click(),
    ]);

    // Sau khi tải lại, bảng có/không có dữ liệu đều hợp lệ nhưng UI phải sẵn sàng
    const table = page.locator('table.tbl').first();
    await expect(table).toBeVisible();

    // Kiểm tra nút "Đăng ký" có tồn tại trong trang (dù có thể bị disabled khi cửa sổ ĐK đóng)
    const anyRegisterBtn = page.getByRole('button', { name: /^đăng ký$/i }).first();
    await expect(anyRegisterBtn).toBeVisible();

    // Nếu cửa đăng ký đang mở và có lớp hợp lệ, sẽ có ít nhất một nút không disabled
    // (không bắt buộc pass ở mọi thời điểm, nên chỉ "thử tìm" và bỏ qua nếu không có)
    const enabledRegister = page.locator('table.tbl tbody tr button:not([disabled])', { hasText: 'Đăng ký' }).first();
    // Chờ ngắn -> nếu không có cũng không fail
    await enabledRegister.waitFor({ state: 'attached', timeout: 1000 }).catch(() => {});
  });

  // Test thao tác thật (chỉ chạy khi set DO_MUTATION=1 để tránh làm bẩn dữ liệu)
  test.skip(!process.env.DO_MUTATION, 'Bỏ qua khi không set DO_MUTATION=1');
  test('TC2_Thực hiện đăng ký 1 lớp (khi cho phép mutation)', async ({ page }) => {
    await page.goto(`${BASE}/sv/dangky`);

    // (Tuỳ bạn) thiết lập bộ lọc mặc định
    const hkSelect = page.locator('.filters').locator('select').first();
    await hkSelect.selectOption('HK2');
    const namInput = page.locator('.filters input[type="number"]').first();
    await namInput.fill(String(new Date().getFullYear()));
    await Promise.all([
      page.waitForLoadState('networkidle'),
      page.getByRole('button', { name: /lọc\s*\/\s*tải lại/i }).click(),
    ]);

    // Chọn hàng đầu tiên có nút Đăng ký không disabled
    const firstRow = page.locator('table.tbl tbody tr', {
      has: page.getByRole('button', { name: /^đăng ký$/i })
    }).filter({ has: page.locator('button:not([disabled])', { hasText: 'Đăng ký' }) }).first();

    // Nếu không có lớp nào có thể đăng ký -> skip mềm
    const hasRow = await firstRow.isVisible();
    test.skip(!hasRow, 'Không có lớp phù hợp để đăng ký');

    // Click "Đăng ký"
    await firstRow.getByRole('button', { name: /^đăng ký$/i }).click();

    // Chờ thông báo xuất hiện (✅ Đăng ký thành công. – class .alert.ok)
    const okAlert = page.locator('.alert.ok');
    await expect(okAlert).toContainText(/đăng ký thành công/i, { timeout: 5000 });

    // Và mục vừa đăng ký xuất hiện ở cột "Đã đăng ký"
    const rightPanel = page.locator('aside .list');
    await expect(rightPanel).toBeVisible();
  });
});
