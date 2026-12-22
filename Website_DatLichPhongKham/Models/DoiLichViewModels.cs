namespace Website_DatLichPhongKham.Models;

// Trang bệnh nhân mở bằng link token trong email để chọn khung giờ mới.
public enum DoiLichTrangThaiTrang
{
    SanSang,      // có đề xuất để chọn
    KhongHopLe,   // token sai, thiếu, hoặc đã dùng xong
    DaXuLy,       // lịch không còn ở trạng thái chờ đổi lịch
    HetHan        // không còn đề xuất nào còn hạn
}

public class DoiLichPageViewModel
{
    public string Token { get; set; } = string.Empty;
    public DoiLichTrangThaiTrang TrangThai { get; set; } = DoiLichTrangThaiTrang.KhongHopLe;
    public string? ThongBaoLoi { get; set; }

    public string TenBenhNhan { get; set; } = string.Empty;
    public string TenDichVu { get; set; } = string.Empty;
    public string TenBacSi { get; set; } = string.Empty;
    public DateOnly NgayCu { get; set; }
    public TimeOnly GioCuBatDau { get; set; }
    public TimeOnly GioCuKetThuc { get; set; }
    public DateTime? HanPhanHoi { get; set; }

    public List<DoiLichDeXuatItem> DeXuats { get; set; } = new();
    public bool CoDeXuatChon => DeXuats.Any(d => d.CoTheChon);
}

public class DoiLichDeXuatItem
{
    public int MaDeXuat { get; set; }
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public bool CoTheChon { get; set; }
    public string? LyDoKhongChon { get; set; }
}

public class KetQuaDoiLich
{
    public bool ThanhCong { get; set; }
    public string Message { get; set; } = string.Empty;

    // Chỉ có khi chọn đề xuất thành công.
    public int? MaLichHenMoi { get; set; }
    public string? TenBacSi { get; set; }
    public string? TenDichVu { get; set; }
    public DateOnly? Ngay { get; set; }
    public TimeOnly? GioBatDau { get; set; }
    public TimeOnly? GioKetThuc { get; set; }

    // Bệnh nhân chọn hủy lịch thay vì đổi.
    public bool DaHuyLich { get; set; }

    public static KetQuaDoiLich Loi(string message) => new() { Message = message };
}
