using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

public partial class BenhNhan
{
    public int Id { get; set; }

    public int MaTaiKhoan { get; set; }

    public string HoTen { get; set; } = null!;

    public DateOnly NgaySinh { get; set; }

    public string GioiTinh { get; set; } = null!;

    public string DiaChi { get; set; } = null!;

    public virtual ICollection<LichHen> LichHens { get; set; } = new List<LichHen>();

    public virtual Account MaTaiKhoanNavigation { get; set; } = null!;
}
