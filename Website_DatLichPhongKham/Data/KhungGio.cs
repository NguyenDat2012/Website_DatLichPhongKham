using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class KhungGio
{
    public int Id { get; set; }

    public int MaCa { get; set; }

    public TimeOnly GioBatDau { get; set; }

    public TimeOnly GioKetThuc { get; set; }

    public string TrangThai { get; set; } = null!;

    public string? LyDoKhoa { get; set; }

    public virtual ICollection<DeXuatDoiLich> DeXuatDoiLiches { get; set; } = new List<DeXuatDoiLich>();

    public virtual LichHen? LichHen { get; set; }

    public virtual CaLamViec MaCaNavigation { get; set; } = null!;
}
