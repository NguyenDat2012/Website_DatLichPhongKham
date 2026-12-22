using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Website_DatLichPhongKham.Data;

public partial class QlDatLichPhongKhamContext : DbContext
{
    public QlDatLichPhongKhamContext()
    {
    }

    public QlDatLichPhongKhamContext(DbContextOptions<QlDatLichPhongKhamContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<BacSi> BacSis { get; set; }

    public virtual DbSet<BacSiDichVu> BacSiDichVus { get; set; }

    public virtual DbSet<BenhNhan> BenhNhans { get; set; }

    public virtual DbSet<CaLamViec> CaLamViecs { get; set; }

    public virtual DbSet<DeXuatDoiLich> DeXuatDoiLiches { get; set; }

    public virtual DbSet<DichVu> DichVus { get; set; }

    public virtual DbSet<KhungGio> KhungGios { get; set; }

    public virtual DbSet<LichHen> LichHens { get; set; }

    public virtual DbSet<ThongBao> ThongBaos { get; set; }

    public virtual DbSet<DonBaoBan> DonBaoBans { get; set; }

//    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
//#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
//        => optionsBuilder.UseSqlServer("Server=DESKTOP-8U6RT0C\\SQL2022;Database=QL_DatLichPK;Trusted_Connection=True;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Account");

            entity.HasIndex(e => e.Email, "UQ_Account_Email").IsUnique();

            entity.HasIndex(e => e.SoDienThoai, "UQ_Account_SoDienThoai").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.MatKhau)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.NgayTao)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.SoDienThoai)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
        });

        modelBuilder.Entity<BacSi>(entity =>
        {
            entity.ToTable("BacSi");

            entity.HasIndex(e => e.MaTaiKhoan, "UQ_BacSi_MaTaiKhoan").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AnhDaiDien).HasMaxLength(255);
            entity.Property(e => e.GioiThieu).HasMaxLength(255);
            entity.Property(e => e.GioiTinh).HasMaxLength(10);
            entity.Property(e => e.HoTen).HasMaxLength(50);
            entity.Property(e => e.HocVi).HasMaxLength(255);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);

            entity.HasOne(d => d.MaTaiKhoanNavigation).WithOne(p => p.BacSi)
                .HasForeignKey<BacSi>(d => d.MaTaiKhoan)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_Account_BacSi");
        });

        modelBuilder.Entity<BacSiDichVu>(entity =>
        {
            entity.ToTable("BacSiDichVu");

            entity.HasIndex(e => new { e.MaBacSi, e.MaDichVu }, "UX_BacSiDichVu_BacSi_DichVu").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.TrangThai).HasDefaultValue(true);

            entity.HasOne(d => d.MaBacSiNavigation).WithMany(p => p.BacSiDichVus)
                .HasForeignKey(d => d.MaBacSi)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_BacSi_BacSiDichVu");

            entity.HasOne(d => d.MaDichVuNavigation).WithMany(p => p.BacSiDichVus)
                .HasForeignKey(d => d.MaDichVu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_DichVu_BacSiDichVu");
        });

        modelBuilder.Entity<BenhNhan>(entity =>
        {
            entity.ToTable("BenhNhan");

            entity.HasIndex(e => e.MaTaiKhoan, "UQ_BenhNhan_MaTaiKhoan").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DiaChi).HasMaxLength(100);
            entity.Property(e => e.GioiTinh).HasMaxLength(10);
            entity.Property(e => e.HoTen).HasMaxLength(50);

            entity.HasOne(d => d.MaTaiKhoanNavigation).WithOne(p => p.BenhNhan)
                .HasForeignKey<BenhNhan>(d => d.MaTaiKhoan)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_Account_BenhNhan");
        });

        modelBuilder.Entity<CaLamViec>(entity =>
        {
            entity.ToTable("CaLamViec");

            entity.HasIndex(e => new { e.MaBacSi, e.NgayLam, e.LoaiCa }, "UX_CaLamViec_BacSi_Ngay_Ca").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.LoaiCa)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.TrangThai)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.MaBacSiNavigation).WithMany(p => p.CaLamViecs)
                .HasForeignKey(d => d.MaBacSi)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_BacSi_CaLamViec");
        });

        modelBuilder.Entity<DeXuatDoiLich>(entity =>
        {
            entity.ToTable("DeXuatDoiLich");

            entity.HasIndex(e => e.MaLichHenCu, "IX_DeXuatDoiLich_LichHenCu");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.HetHan).HasColumnType("datetime");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(15)
                .IsUnicode(false);

            entity.HasOne(d => d.MaBacSiDichVuMoiNavigation).WithMany(p => p.DeXuatDoiLiches)
                .HasForeignKey(d => d.MaBacSiDichVuMoi)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_BacSiDichVu_DeXuatDoiLich");

            entity.HasOne(d => d.MaKhungGioMoiNavigation).WithMany(p => p.DeXuatDoiLiches)
                .HasForeignKey(d => d.MaKhungGioMoi)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_KhungGio_DeXuatDoiLich");

            entity.HasOne(d => d.MaLichHenCuNavigation).WithMany(p => p.DeXuatDoiLiches)
                .HasForeignKey(d => d.MaLichHenCu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_LichHen_DeXuatDoiLich");
        });

        modelBuilder.Entity<DichVu>(entity =>
        {
            entity.ToTable("DichVu");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.GiaKham).HasColumnType("decimal(12, 0)");
            entity.Property(e => e.Loai).HasMaxLength(50);
            entity.Property(e => e.MoTa).HasMaxLength(255);
            entity.Property(e => e.TenDichVu).HasMaxLength(255);
            entity.Property(e => e.TrangThai).HasDefaultValue(true);
        });

        modelBuilder.Entity<KhungGio>(entity =>
        {
            entity.ToTable("KhungGio");

            entity.HasIndex(e => new { e.MaCa, e.GioBatDau }, "UX_KhungGio_Ca_GioBatDau").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsConcurrencyToken();

            entity.HasOne(d => d.MaCaNavigation).WithMany(p => p.KhungGios)
                .HasForeignKey(d => d.MaCa)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_CaLamViec_KhungGio");
        });

        modelBuilder.Entity<LichHen>(entity =>
        {
            entity.ToTable("LichHen");

            entity.HasIndex(e => new { e.MaBenhNhan, e.TrangThai }, "IX_LichHen_BenhNhan_TrangThai");

            entity.HasIndex(e => e.MaKhungGio, "IX_LichHen_KhungGio");

            entity.HasIndex(e => e.MaKhungGio, "UX_LichHen_KhungGio_Active")
                .IsUnique()
                .HasFilter("([TrangThai]<>N'DaHuy')");

            entity.HasIndex(e => e.TokenDoiLich, "UX_LichHen_Token")
                .IsUnique()
                .HasFilter("([TokenDoiLich] IS NOT NULL)");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.GiaKham).HasColumnType("decimal(12, 0)");
            entity.Property(e => e.LyDoHuy).HasMaxLength(255);
            entity.Property(e => e.MoTaTinhTrang).HasMaxLength(255);
            entity.Property(e => e.NgayTao)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.NguoiHuy)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.TokenDoiLich)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.TrangThai).HasMaxLength(15);

            entity.HasOne(d => d.MaBacSiDichVuNavigation).WithMany(p => p.LichHens)
                .HasForeignKey(d => d.MaBacSiDichVu)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_BacSiDichVu_LichHen");

            entity.HasOne(d => d.MaBenhNhanNavigation).WithMany(p => p.LichHens)
                .HasForeignKey(d => d.MaBenhNhan)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_BenhNhan_LichHen");

            entity.HasOne(d => d.MaKhungGioNavigation).WithOne(p => p.LichHen)
                .HasForeignKey<LichHen>(d => d.MaKhungGio)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_KhungGio_LichHen");

            entity.HasOne(d => d.MaLichHenMoiNavigation).WithMany(p => p.InverseMaLichHenMoiNavigation)
                .HasForeignKey(d => d.MaLichHenMoi)
                .HasConstraintName("fk_LichHen_LichHenMoi");
        });

        modelBuilder.Entity<ThongBao>(entity =>
        {
            entity.ToTable("ThongBao");

            entity.HasIndex(e => new { e.TrangThaiGui, e.ThoiDiemDuKien }, "IX_ThongBao_TrangThai_DuKien");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Kenh)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Loai)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.LoiGui).HasMaxLength(255);
            entity.Property(e => e.NoiDung).HasMaxLength(255);
            entity.Property(e => e.ThoiDiemDuKien).HasColumnType("datetime");
            entity.Property(e => e.ThoiDiemGui).HasColumnType("datetime");
            entity.Property(e => e.TrangThaiGui)
                .HasMaxLength(15)
                .IsUnicode(false);

            entity.HasOne(d => d.MaLichHenNavigation).WithMany(p => p.ThongBaos)
                .HasForeignKey(d => d.MaLichHen)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_LichHen_ThongBao");
        });

        modelBuilder.Entity<DonBaoBan>(entity =>
        {
            entity.ToTable("DonBaoBan");

            entity.HasIndex(e => new { e.TrangThai, e.NgayBan }, "IX_DonBaoBan_TrangThai_Ngay");

            entity.HasIndex(e => new { e.MaBacSi, e.NgayBan }, "IX_DonBaoBan_BacSi");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.LyDo).HasMaxLength(255);
            entity.Property(e => e.LyDoTuChoi).HasMaxLength(255);
            entity.Property(e => e.NgayTao)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.NgayXuLy).HasColumnType("datetime");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(15)
                .IsUnicode(false);

            entity.HasOne(d => d.MaBacSiNavigation).WithMany()
                .HasForeignKey(d => d.MaBacSi)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BacSi_DonBaoBan");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
