using System.Collections.Generic;

namespace QLSINHVIEN2.Data;

public class LopHocPhan
{
    public string MaLHP { get; set; } = default!;
    public string MaMH { get; set; } = default!;
    public string MaGV { get; set; } = default!;

    public byte Thu { get; set; }            // 2..8
    public byte TietBatDau { get; set; }     // >=1
    public byte TietKetThuc { get; set; }    // >= TietBatDau

    // Computed column (persisted)
    public int? SoTiet { get; private set; }

    public string? Phong { get; set; }
    public int SoLuongToiDa { get; set; }
    public string HocKy { get; set; } = default!;
    public int NamHoc { get; set; }
    public string TrangThai { get; set; } = "Mo";

    public MonHoc MonHoc { get; set; } = default!;
    public GiangVien GiangVien { get; set; } = default!;

    public ICollection<DangKyHoc> DangKyHocs { get; set; } = new List<DangKyHoc>();
}

