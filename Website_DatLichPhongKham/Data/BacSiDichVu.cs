using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class BacSiDichVu
{
    public int Id { get; set; }

    public int MaBacSi { get; set; }

    public int MaDichVu { get; set; }

    public bool TrangThai { get; set; }

    public virtual ICollection<DeXuatDoiLich> DeXuatDoiLiches { get; set; } = new List<DeXuatDoiLich>();

    public virtual ICollection<LichHen> LichHens { get; set; } = new List<LichHen>();

    public virtual BacSi MaBacSiNavigation { get; set; } = null!;

    public virtual DichVu MaDichVuNavigation { get; set; } = null!;
}
