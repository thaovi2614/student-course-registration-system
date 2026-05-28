using System.Collections.Generic;

namespace QLSINHVIEN2.Data;

public class GiangVien
{
    public string MaGV { get; set; } = default!;
    public string HoTen { get; set; } = default!;
    public string Khoa { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string MatKhau { get; set; } = default!;
    public string Role { get; set; } = default!;

    public ICollection<LopHocPhan> LopHocPhans { get; set; } = new List<LopHocPhan>();
}
