using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class ThongBao
{
    public int Id { get; set; }

    public int MaLichHen { get; set; }

    public string Kenh { get; set; } = null!;

    public string Loai { get; set; } = null!;

    public string NoiDung { get; set; } = null!;

    public DateTime ThoiDiemDuKien { get; set; }

    public DateTime? ThoiDiemGui { get; set; }

    public string TrangThaiGui { get; set; } = null!;

    public int SoLanThu { get; set; }

    public string? LoiGui { get; set; }

    public virtual LichHen MaLichHenNavigation { get; set; } = null!;
}
