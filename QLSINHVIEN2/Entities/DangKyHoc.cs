using System;

namespace QLSINHVIEN2.Data;

public class DangKyHoc
{
    public int Id { get; set; }
    public string MaSV { get; set; } = default!;
    public string MaLHP { get; set; } = default!;
    public DateTime NgayDangKy { get; set; }
    public string TrangThai { get; set; } = default!; // "DangHoc" | "DaHuy" | "DaHoanThanh" ...

    public SinhVien SinhVien { get; set; } = default!;
    public LopHocPhan LopHocPhan { get; set; } = default!;
}
