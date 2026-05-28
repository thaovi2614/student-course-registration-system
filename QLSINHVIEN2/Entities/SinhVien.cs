// Entities/SinhVien.cs
using System.Collections.Generic;

namespace QLSINHVIEN2.Data;

public class SinhVien
{
    public string MaSV { get; set; } = default!;
    public string HoTen { get; set; } = default!;
    public string Lop { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string MatKhau { get; set; } = default!;
    public string Role { get; set; } = default!;
    public string TrangThai { get; set; } = default!;

    public ICollection<DangKyHoc> DangKyHocs { get; set; } = new List<DangKyHoc>();
}
