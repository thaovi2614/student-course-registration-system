// Entities/CauHinhDangKy.cs
using System;

namespace QLSINHVIEN2.Data;

public class CauHinhDangKy
{
    public string HocKy { get; set; } = default!;
    public int NamHoc { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
}
