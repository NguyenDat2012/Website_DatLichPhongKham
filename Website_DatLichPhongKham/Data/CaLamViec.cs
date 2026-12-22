using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class CaLamViec
{
    public int Id { get; set; }

    public int MaBacSi { get; set; }

    public DateOnly NgayLam { get; set; }

    public string LoaiCa { get; set; } = null!;

    public TimeOnly GioBatDau { get; set; }

    public TimeOnly GioKetThuc { get; set; }

    public string TrangThai { get; set; } = null!;

    public virtual ICollection<KhungGio> KhungGios { get; set; } = new List<KhungGio>();

    public virtual BacSi MaBacSiNavigation { get; set; } = null!;
}
