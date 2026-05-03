using AirlineTicketManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace AirlineTicketManagementSystem.Data
{
    public class AppDbContext : DbContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AppDbContext(
            DbContextOptions<AppDbContext> options,
            IHttpContextAccessor httpContextAccessor)
            : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        // ==============================
        // DbSets (CÁC BẢNG TRONG DATABASE)
        // ==============================

        public DbSet<KhachHang> KhachHangs { get; set; }
        public DbSet<NhanVien> NhanViens { get; set; }
        public DbSet<TaiKhoan> TaiKhoans { get; set; }

        public DbSet<VaiTro> VaiTros { get; set; }
        public DbSet<ChucNang> ChucNangs { get; set; }
        public DbSet<PhanQuyen> PhanQuyens { get; set; }
        public DbSet<NghiPhepNam> NghiPhepNams { get; set; }
        public DbSet<ChamCong> ChamCongs { get; set; }

        public DbSet<Luong> Luongs { get; set; }
        public DbSet<DonNghiPhep> DonNghiPheps { get; set; }

        public DbSet<HoaDon> HoaDons { get; set; }
        public DbSet<ChiTietHoaDon> ChiTietHoaDons { get; set; }

        public DbSet<Ve> Ves { get; set; }
        public DbSet<VeKhachHang> VeKhachHangs { get; set; }

        public DbSet<KhoVe> KhoVes { get; set; }

        public DbSet<PhieuNhapVe> PhieuNhapVes { get; set; }
        public DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; }

        public DbSet<HangHangKhong> HangHangKhongs { get; set; }
        public DbSet<ChuyenBay> ChuyenBays { get; set; }
        public DbSet<MayBay> MayBays { get; set; }
        public DbSet<SanBay> SanBays { get; set; }

        public DbSet<HangDichVu> HangDichVus { get; set; }
        public DbSet<HangKhachHang> HangKhachHangs { get; set; }

        public DbSet<ChuongTrinhKhuyenMai> ChuongTrinhKhuyenMais { get; set; }
        public DbSet<ChiTietKhuyenMai> ChiTietKhuyenMais { get; set; }

        public DbSet<NhatKyHeThong> NhatKyHeThongs { get; set; }

        // 👉 THÊM MỚI: BẢNG QUY ĐỊNH HÃNG BAY
        public DbSet<AirlinePolicy> AirlinePolicies { get; set; }


        // ==============================
        // Fluent API
        // ==============================

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ==============================
            // CẤU HÌNH CHO BẢNG MỚI: AirlinePolicy
            // ==============================
            modelBuilder.Entity<AirlinePolicy>()
                .HasIndex(a => a.Code)
                .IsUnique();

            modelBuilder.Entity<DonNghiPhep>()
                .Property(d => d.TrangThai)
                .HasConversion<string>();

            modelBuilder.Entity<DonNghiPhep>()
                .Property(d => d.LoaiNghi)
                .HasConversion<string>();

            // ==============================
            // COMPOSITE KEYS
            // ==============================

            modelBuilder.Entity<PhanQuyen>()
                .HasKey(p => new { p.MaVaiTro, p.MaChucNang });

            modelBuilder.Entity<ChiTietPhieuNhap>()
                .HasKey(p => new { p.MaPhieuNhap, p.MaKhoVe });

            modelBuilder.Entity<ChiTietKhuyenMai>()
                .HasKey(k => new
                {
                    k.MaKM,
                    k.MaHangDichVu,
                    k.MaChuyenBay,
                    k.MaHangHangKhong,
                    k.MaHangKH
                });

            // ==============================
            // DECIMAL PRECISION
            // ==============================

            modelBuilder.Entity<HoaDon>(e =>
            {
                e.Property(x => x.TongTien).HasPrecision(18, 2);
                e.Property(x => x.ThanhTien).HasPrecision(18, 2);
                e.Property(x => x.TongTienKM).HasPrecision(18, 2);
            });

            modelBuilder.Entity<ChiTietHoaDon>(e =>
            {
                e.Property(x => x.GiaGoc).HasPrecision(18, 2);
                e.Property(x => x.GiaSauKhuyenMai).HasPrecision(18, 2);
            });

            modelBuilder.Entity<Ve>()
                .Property(v => v.TienThue)
                .HasPrecision(18, 2);

            // ==============================
            // 🔥 FIX CASCADE (QUAN TRỌNG)
            // ==============================

            modelBuilder.Entity<Ve>()
             .HasIndex(x => new { x.MaKhoVe, x.SoGhe })
             .IsUnique();

            modelBuilder.Entity<KhachHang>().ToTable("KhachHang");
            modelBuilder.Entity<VeKhachHang>().ToTable("VeKhachHang");
            modelBuilder.Entity<KhoVe>().ToTable("KhoVe");
            modelBuilder.Entity<ChuyenBay>().ToTable("ChuyenBay");
            modelBuilder.Entity<HangHangKhong>().ToTable("HangHangKhong");


            // ==============================
            // RELATIONSHIPS (ALL RESTRICT)
            // ==============================

            modelBuilder.Entity<DonNghiPhep>()
                .HasOne(d => d.NhanVien)
                .WithMany(n => n.DonXinNghis)
                .HasForeignKey(d => d.MaNV)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DonNghiPhep>()
                .HasOne(d => d.NhanVienDuyet)
                .WithMany(n => n.DonDaDuyets)
                .HasForeignKey(d => d.MaNVDuyet)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<KhoVe>()
                .HasOne(k => k.HangDichVu)
                .WithMany() // Hoặc .WithMany(h => h.KhoVes) nếu có collection
                .HasForeignKey(k => k.MaHangDichVu);

            modelBuilder.Entity<TaiKhoan>().ToTable("TaiKhoan");

            modelBuilder.Entity<TaiKhoan>()
                .HasOne(t => t.VaiTro)
                .WithMany(v => v.TaiKhoans)
                .HasForeignKey(t => t.MaVaiTro)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaiKhoan>()
                .HasOne(t => t.NhanVien)
                .WithOne(nv => nv.TaiKhoan)
                .HasForeignKey<NhanVien>(nv => nv.MaTaiKhoan);

            modelBuilder.Entity<TaiKhoan>()
                .HasOne(t => t.KhachHang)
                .WithOne(kh => kh.TaiKhoan)
                .HasForeignKey<KhachHang>(kh => kh.MaTaiKhoan);


            modelBuilder.Entity<HoaDon>()
                .HasOne(h => h.KhachHang)
                .WithMany(k => k.HoaDons)
                .HasForeignKey(h => h.MaKH)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<HoaDon>()
                .HasOne(h => h.NhanVien)
                .WithMany(n => n.HoaDons)
                .HasForeignKey(h => h.MaNV)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChuyenBay>()
                .HasOne(c => c.SanBayDi)
                .WithMany(s => s.ChuyenBayDi)
                .HasForeignKey(c => c.MaSanBayDi)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChuyenBay>()
                .HasOne(c => c.SanBayDen)
                .WithMany(s => s.ChuyenBayDen)
                .HasForeignKey(c => c.MaSanBayDen)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChuyenBay>()
                .HasOne(c => c.MayBay)
                .WithMany(m => m.ChuyenBays)
                .HasForeignKey(c => c.SoHieuMayBay)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChuyenBay>()
                .HasOne(c => c.HangHangKhong)
                .WithMany(h => h.ChuyenBays)
                .HasForeignKey(c => c.MaHangHangKhong)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<VaiTro>()
                .Property(x => x.TrangThai)
                .HasConversion<int>();


            modelBuilder.Entity<HoaDon>().ToTable("HoaDon");

            // ==============================
            // KHUYẾN MÃI
            // ==============================

            modelBuilder.Entity<ChiTietKhuyenMai>()
                .HasOne(c => c.ChuongTrinhKhuyenMai)
                .WithMany(k => k.ChiTietKhuyenMais)
                .HasForeignKey(c => c.MaKM)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChiTietKhuyenMai>()
                .HasOne(c => c.HangDichVu)
                .WithMany(h => h.ChiTietKhuyenMais)
                .HasForeignKey(c => c.MaHangDichVu)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChiTietKhuyenMai>()
                .HasOne(c => c.ChuyenBay)
                .WithMany(cb => cb.ChiTietKhuyenMais)
                .HasForeignKey(c => c.MaChuyenBay)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChiTietKhuyenMai>()
                .HasOne(c => c.HangHangKhong)
                .WithMany(h => h.ChiTietKhuyenMais)
                .HasForeignKey(c => c.MaHangHangKhong)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ChiTietKhuyenMai>()
                .HasOne(c => c.HangKhachHang)
                .WithMany(h => h.ChiTietKhuyenMais)
                .HasForeignKey(c => c.MaHangKH)
                .OnDelete(DeleteBehavior.Restrict);

            // ==========================================
            // 🔥 CẤU HÌNH FIX LỖI TÊN CỘT VÀ NULLABLE
            // ==========================================

            // 1. Chỉ định rõ quan hệ KhoVe -> HangDichVu (Fix lỗi HangDichVuMaHangDichVu)
            modelBuilder.Entity<KhoVe>()
                .HasOne(k => k.HangDichVu)
                .WithMany()
                .HasForeignKey(k => k.MaHangDichVu)
                .OnDelete(DeleteBehavior.Restrict);

            // 2. Cho phép MaKH trong HoaDon nhận NULL (Luồng khách vãng lai)
            modelBuilder.Entity<HoaDon>()
                .Property(h => h.MaKH)
                .IsRequired(false);

            // 3. Cho phép MaKhachHang trong VeKhachHang nhận NULL
            modelBuilder.Entity<VeKhachHang>()
                .Property(v => v.MaKhachHang)
                .IsRequired(false);

            // 4. Đảm bảo PNR không bị NULL
            modelBuilder.Entity<HoaDon>()
                .Property(h => h.PNR)
                .IsRequired()
                .HasMaxLength(10);
        }

        // ==============================
        // AUDIT LOG (GHI NHẬT KÝ HỆ THỐNG TỰ ĐỘNG)
        // ==============================

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var auditEntries = OnBeforeSaveChanges();

            var result = await base.SaveChangesAsync(cancellationToken);

            if (auditEntries.Any())
            {
                foreach (var entry in auditEntries)
                {
                    NhatKyHeThongs.Add(entry.ToAudit()); // Đảm bảo class AuditEntry có method ToAudit()
                }

                await base.SaveChangesAsync(cancellationToken);
            }

            return result;
        }

        public override int SaveChanges()
        {
            return SaveChangesAsync().GetAwaiter().GetResult();
        }

        private List<AuditEntry> OnBeforeSaveChanges()
        {
            ChangeTracker.DetectChanges();
            var auditEntries = new List<AuditEntry>();

            var user = _httpContextAccessor.HttpContext?.User?.Identity?.Name ?? "System";

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.Entity is NhatKyHeThong ||
                    entry.State == EntityState.Detached ||
                    entry.State == EntityState.Unchanged)
                    continue;

                var audit = new AuditEntry(entry)
                {
                    TenBang = entry.Metadata.ClrType.Name,
                    NguoiThucHien = user
                };

                foreach (var prop in entry.Properties)
                {
                    if (prop.Metadata.IsPrimaryKey())
                    {
                        audit.KhoaChinh = prop.CurrentValue?.ToString();
                        continue;
                    }

                    switch (entry.State)
                    {
                        case EntityState.Added:
                            audit.HanhDong = "Thêm";
                            audit.GiaTriMoi[prop.Metadata.Name] = prop.CurrentValue;
                            break;

                        case EntityState.Deleted:
                            audit.HanhDong = "Xóa";
                            audit.GiaTriCu[prop.Metadata.Name] = prop.OriginalValue;
                            break;

                        case EntityState.Modified:
                            if (prop.IsModified)
                            {
                                audit.HanhDong = "Sửa";
                                audit.GiaTriCu[prop.Metadata.Name] = prop.OriginalValue;
                                audit.GiaTriMoi[prop.Metadata.Name] = prop.CurrentValue;
                            }
                            break;
                    }
                }

                auditEntries.Add(audit);
            }

            return auditEntries;
        }
    }
}