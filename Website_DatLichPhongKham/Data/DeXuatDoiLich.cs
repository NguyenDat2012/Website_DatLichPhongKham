using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class DeXuatDoiLich
{
    public int Id { get; set; }

    public int MaLichHenCu { get; set; }

    public int MaKhungGioMoi { get; set; }

    public int MaBacSiDichVuMoi { get; set; }

    public DateTime HetHan { get; set; }

    public string TrangThai { get; set; } = null!;

    public virtual BacSiDichVu MaBacSiDichVuMoiNavigation { get; set; } = null!;

    public virtual KhungGio MaKhungGioMoiNavigation { get; set; } = null!;

    public virtual LichHen MaLichHenCuNavigation { get; set; } = null!;
}
