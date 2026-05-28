using System.Collections.Generic;

namespace QLSINHVIEN2.Data;

public class MonHoc
{
    public string MaMH { get; set; } = default!;
    public string TenMH { get; set; } = default!;
    public int SoTC { get; set; }

    // Self-reference prerequisite
    public string? MaMH_TienQuyet { get; set; }
    public MonHoc? TienQuyet { get; set; }
    public ICollection<MonHoc> MonHocsYeuCauMonNay { get; set; } = new List<MonHoc>();

    public ICollection<LopHocPhan> LopHocPhans { get; set; } = new List<LopHocPhan>();
}

