using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class LichHen
{
    public int Id { get; set; }

    public int MaBenhNhan { get; set; }

    public int MaBacSiDichVu { get; set; }

    public int MaKhungGio { get; set; }

    public string? MoTaTinhTrang { get; set; }

    public decimal GiaKham { get; set; }

    public string TrangThai { get; set; } = null!;

    public string? NguoiHuy { get; set; }

    public string? LyDoHuy { get; set; }

    public DateTime NgayTao { get; set; }

    public string? TokenDoiLich { get; set; }

    public int? MaLichHenMoi { get; set; }

    public virtual ICollection<DeXuatDoiLich> DeXuatDoiLiches { get; set; } = new List<DeXuatDoiLich>();

    public virtual ICollection<LichHen> InverseMaLichHenMoiNavigation { get; set; } = new List<LichHen>();

    public virtual BacSiDichVu MaBacSiDichVuNavigation { get; set; } = null!;

    public virtual BenhNhan MaBenhNhanNavigation { get; set; } = null!;

    public virtual KhungGio MaKhungGioNavigation { get; set; } = null!;

    public virtual LichHen? MaLichHenMoiNavigation { get; set; }

    public virtual ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
}
