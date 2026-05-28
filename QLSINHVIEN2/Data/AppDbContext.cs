// AppDbContext.cs

using Microsoft.EntityFrameworkCore;

namespace QLSINHVIEN2.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<SinhVien> SinhVien => Set<SinhVien>();
    public DbSet<GiangVien> GiangVien => Set<GiangVien>();
    public DbSet<MonHoc> MonHoc => Set<MonHoc>();
    public DbSet<LopHocPhan> LopHocPhan => Set<LopHocPhan>();
    public DbSet<DangKyHoc> DangKyHoc => Set<DangKyHoc>();
    public DbSet<CauHinhDangKy> CauHinhDangKy => Set<CauHinhDangKy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ===== SinhVien =====
        modelBuilder.Entity<SinhVien>(e =>
        {
            e.ToTable("SinhVien");
            e.HasKey(x => x.MaSV);
            e.Property(x => x.MaSV).HasMaxLength(10).IsUnicode(true);
            e.Property(x => x.HoTen).HasMaxLength(100).IsRequired();
            e.Property(x => x.Lop).HasMaxLength(50).IsRequired();
            e.Property(x => x.Email).HasMaxLength(100).IsRequired();
            e.Property(x => x.MatKhau).HasMaxLength(100).IsRequired();
            e.Property(x => x.Role).HasMaxLength(50).IsRequired();
            e.Property(x => x.TrangThai).HasMaxLength(50).IsRequired();
            e.HasMany(x => x.DangKyHocs)
             .WithOne(x => x.SinhVien)
             .HasForeignKey(x => x.MaSV);
        });

        // ===== GiangVien =====
        modelBuilder.Entity<GiangVien>(e =>
        {
            e.ToTable("GiangVien");
            e.HasKey(x => x.MaGV);
            e.Property(x => x.MaGV).HasMaxLength(10);
            e.Property(x => x.HoTen).HasMaxLength(100).IsRequired();
            e.Property(x => x.Khoa).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(100).IsRequired();
            e.Property(x => x.MatKhau).HasMaxLength(100).IsRequired();
            e.Property(x => x.Role).HasMaxLength(50).IsRequired();

            e.HasMany(x => x.LopHocPhans)
             .WithOne(x => x.GiangVien)
             .HasForeignKey(x => x.MaGV);
        });

        // ===== MonHoc (self-referencing prerequisite) =====
        modelBuilder.Entity<MonHoc>(e =>
        {
            e.ToTable("MonHoc");
            e.HasKey(x => x.MaMH);
            e.Property(x => x.MaMH).HasMaxLength(10);
            e.Property(x => x.TenMH).HasMaxLength(100).IsRequired();
            e.Property(x => x.SoTC).IsRequired();

            e.Property(x => x.MaMH_TienQuyet).HasMaxLength(10);
            e.HasOne(x => x.TienQuyet)
             .WithMany(x => x.MonHocsYeuCauMonNay)
             .HasForeignKey(x => x.MaMH_TienQuyet)
             .OnDelete(DeleteBehavior.NoAction); // giữ nguyên theo FK mặc định

            e.HasMany(x => x.LopHocPhans)
             .WithOne(x => x.MonHoc)
             .HasForeignKey(x => x.MaMH);
        });

        // ===== LopHocPhan =====
        modelBuilder.Entity<LopHocPhan>(e =>
        {
            e.ToTable("LopHocPhan");
            e.HasKey(x => x.MaLHP);
            e.Property(x => x.MaLHP).HasMaxLength(10);

            e.Property(x => x.MaMH).HasMaxLength(10).IsRequired();
            e.Property(x => x.MaGV).HasMaxLength(10).IsRequired();

            e.Property(x => x.Thu).HasColumnType("TINYINT").IsRequired();
            e.Property(x => x.TietBatDau).HasColumnType("TINYINT").IsRequired();
            e.Property(x => x.TietKetThuc).HasColumnType("TINYINT").IsRequired();

            // SoTiet computed (PERSISTED)
            e.Property(x => x.SoTiet)
             .HasComputedColumnSql("(CASE WHEN [TietKetThuc] >= [TietBatDau] THEN ([TietKetThuc]-[TietBatDau]+1) END)", stored: true);

            e.Property(x => x.Phong).HasMaxLength(50);
            e.Property(x => x.SoLuongToiDa).IsRequired();
            e.Property(x => x.HocKy).HasMaxLength(20).IsRequired();
            e.Property(x => x.NamHoc).IsRequired();
            e.Property(x => x.TrangThai).HasMaxLength(20).IsRequired().HasDefaultValue("Mo");

            e.HasOne(x => x.MonHoc)
             .WithMany(x => x.LopHocPhans)
             .HasForeignKey(x => x.MaMH);

            e.HasOne(x => x.GiangVien)
             .WithMany(x => x.LopHocPhans)
             .HasForeignKey(x => x.MaGV);

            // Indexes + Unique theo đề xuất
            e.HasIndex(x => new { x.HocKy, x.NamHoc }).HasDatabaseName("IX_LHP_HocKy_NamHoc");
            e.HasIndex(x => new { x.HocKy, x.NamHoc, x.Thu, x.TietBatDau, x.TietKetThuc }).HasDatabaseName("IX_LHP_HK_NH_ThuTiet");
            e.HasIndex(x => new { x.MaGV, x.HocKy, x.NamHoc, x.Thu, x.TietBatDau, x.TietKetThuc, x.Phong })
             .IsUnique()
             .HasDatabaseName("UX_LHP_GV_Slot");

            // Check constraints (SQL Server)
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_LHP_Thu", "[Thu] BETWEEN 2 AND 8");
                t.HasCheckConstraint("CK_LHP_Tiet", "[TietBatDau] >= 1 AND [TietKetThuc] >= [TietBatDau]");
                t.HasCheckConstraint("CK_LHP_SLToiDa", "[SoLuongToiDa] > 0");
            });
        });

        // ===== DangKyHoc =====
        modelBuilder.Entity<DangKyHoc>(e =>
        {
            e.ToTable("DangKyHoc");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.Property(x => x.MaSV).HasMaxLength(10).IsRequired();
            e.Property(x => x.MaLHP).HasMaxLength(10).IsRequired();
            e.Property(x => x.NgayDangKy).HasColumnType("datetime2").IsRequired();
            e.Property(x => x.TrangThai).HasMaxLength(50).IsRequired();

            e.HasOne(x => x.SinhVien)
             .WithMany(x => x.DangKyHocs)
             .HasForeignKey(x => x.MaSV);

            e.HasOne(x => x.LopHocPhan)
             .WithMany(x => x.DangKyHocs)
             .HasForeignKey(x => x.MaLHP);

            e.HasIndex(x => new { x.MaSV, x.MaLHP })
             .IsUnique()
             .HasDatabaseName("UQ_DangKyHoc_MaSV_MaLHP");
        });

        // ===== CauHinhDangKy (composite key) =====
        modelBuilder.Entity<CauHinhDangKy>(e =>
        {
            e.ToTable("CauHinhDangKy");
            e.HasKey(x => new { x.HocKy, x.NamHoc });
            e.Property(x => x.HocKy).HasMaxLength(20).IsRequired();
            e.Property(x => x.NamHoc).IsRequired();
            e.Property(x => x.NgayBatDau).HasColumnType("datetime2").IsRequired();
            e.Property(x => x.NgayKetThuc).HasColumnType("datetime2").IsRequired();
        });

        base.OnModelCreating(modelBuilder);
    }
}
