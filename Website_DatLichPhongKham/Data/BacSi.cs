using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class BacSi
{
    public int Id { get; set; }

    public int MaTaiKhoan { get; set; }

    public string HoTen { get; set; } = null!;

    public DateOnly NgaySinh { get; set; }

    public string GioiTinh { get; set; } = null!;

    public string HocVi { get; set; } = null!;

    public int SoNamKinhNghiem { get; set; }

    public string? GioiThieu { get; set; }

    public bool TrangThai { get; set; }

    public string? AnhDaiDien { get; set; }

    public virtual ICollection<BacSiDichVu> BacSiDichVus { get; set; } = new List<BacSiDichVu>();

    public virtual ICollection<CaLamViec> CaLamViecs { get; set; } = new List<CaLamViec>();

    public virtual Account MaTaiKhoanNavigation { get; set; } = null!;
}
