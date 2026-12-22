using System;
using System.Collections.Generic;

namespace Website_DatLichPhongKham.Data;

// Đơn báo bận đột xuất do bác sĩ gửi, quản trị viên duyệt thì mới khóa khung giờ và gửi đề xuất đổi lịch.
public partial class DonBaoBan
{
    public int Id { get; set; }

    public int MaBacSi { get; set; }

    public DateOnly NgayBan { get; set; }

    public TimeOnly GioBatDau { get; set; }

    public TimeOnly GioKetThuc { get; set; }

    public string LyDo { get; set; } = null!;

    public string TrangThai { get; set; } = null!;

    public DateTime NgayTao { get; set; }

    public int? MaTaiKhoanXuLy { get; set; }

    public DateTime? NgayXuLy { get; set; }

    public string? LyDoTuChoi { get; set; }

    public int? SoKhungKhoa { get; set; }

    public int? SoLichDoiLich { get; set; }

    public virtual BacSi MaBacSiNavigation { get; set; } = null!;
}
