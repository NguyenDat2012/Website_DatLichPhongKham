namespace Website_DatLichPhongKham.Models;

// ViewModel trang lịch hẹn của bác sĩ (/BacSi/Index). Chỉ xem, không có thao tác đổi trạng thái.
public class BacSiViewModel
{
    public const int KichThuocTrangMacDinh = 10;

    // false khi tài khoản đăng nhập không có hồ sơ bác sĩ tương ứng.
    public bool CoHoSo { get; set; }
    public string TenBacSi { get; set; } = string.Empty;
    public string HocVi { get; set; } = string.Empty;

    public DateOnly HomNay { get; set; }
    public bool LocTatCaNgay { get; set; }
    public DateOnly? NgayLoc { get; set; }
    public string NgayParam { get; set; } = string.Empty;
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; } = 1;
    public int TongBanGhi { get; set; }
    public int KichThuocTrang { get; set; } = KichThuocTrangMacDinh;

    // Thống kê trên toàn bộ lịch hẹn của bác sĩ (3 trạng thái hiển thị), không phụ thuộc bộ lọc.
    public int SoTong { get; set; }
    public int SoHomNay { get; set; }
    public int SoDaXacNhan { get; set; }
    public int SoDaCheckIn { get; set; }
    public int SoDaKham { get; set; }

    public List<BacSiLichHenRow> Rows { get; set; } = new();

    public string TenHienThi => string.IsNullOrWhiteSpace(HocVi) ? TenBacSi : $"{HocVi} {TenBacSi}";

    public string TieuDeNgay => LocTatCaNgay
        ? "Tất cả ngày"
        : (NgayLoc ?? HomNay).ToString("dd/MM/yyyy");
}

public class BacSiLichHenRow
{
    public int MaLichHen { get; set; }
    public DateOnly NgayKham { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string TenBenhNhan { get; set; } = string.Empty;
    public int Tuoi { get; set; }
    public string GioiTinh { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string TenDichVu { get; set; } = string.Empty;
    public string? MoTaTinhTrang { get; set; }
    public string TrangThaiDb { get; set; } = string.Empty;
    public string NhanTrangThai { get; set; } = string.Empty;
    public string LoaiTrangThai { get; set; } = string.Empty;
}

public class KetQuaCapNhatDaKham
{
    public bool ThanhCong { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class BacSiQuanLyCaLamViecViewModel
{
    public bool CoHoSo { get; set; }
    public string TenBacSi { get; set; } = string.Empty;
    public string HocVi { get; set; } = string.Empty;
    public DateOnly Ngay { get; set; }
    public DateOnly HomNay { get; set; }
    public List<BacSiCaLamViecNgay> CacNgay { get; set; } = new();
    public List<BacSiCaLamViecItem> CaTrongNgay { get; set; } = new();
    public List<BacSiDonBaoBanItem> DonBaoBans { get; set; } = new();
    public int SoDonChoDuyet => DonBaoBans.Count(d => d.TrangThai == ClinicBookingStatuses.DonChoDuyet);
    public DateOnly NgayMacDinhDon => Ngay < HomNay ? HomNay : Ngay;
    public string TenHienThi => string.IsNullOrWhiteSpace(HocVi) ? TenBacSi : $"{HocVi} {TenBacSi}";
}

public class BacSiCaLamViecNgay
{
    public DateOnly Ngay { get; set; }
    public string Thu { get; set; } = string.Empty;
    public int SoCa { get; set; }
    public bool DuocChon { get; set; }
}

public class BacSiCaLamViecItem
{
    public int MaCa { get; set; }
    public string LoaiCa { get; set; } = string.Empty;
    public string TenCa => LoaiCa == ClinicBookingStatuses.CaSang ? "Ca sáng" : LoaiCa == ClinicBookingStatuses.CaChieu ? "Ca chiều" : LoaiCa;
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public List<BacSiKhungGioItem> KhungGios { get; set; } = new();
}

public class BacSiKhungGioItem
{
    public int Id { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public int? MaBenhNhan { get; set; }
    public string? TenBenhNhan { get; set; }
    public string? TrangThaiLichHen { get; set; }
}

// Dữ liệu form gửi đơn báo bận (bind từ form, kiểm tra ở BacSiService).
public class BacSiTaoDonBaoBanInput
{
    public DateOnly? Ngay { get; set; }
    public TimeOnly? GioBatDau { get; set; }
    public TimeOnly? GioKetThuc { get; set; }
    public string? LyDo { get; set; }
}

public class BacSiDonBaoBanItem
{
    public int Id { get; set; }
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public string NhanTrangThai { get; set; } = string.Empty;
    public string LoaiTrangThai { get; set; } = string.Empty;
    public DateTime NgayTao { get; set; }
    public string? LyDoTuChoi { get; set; }
    public int? SoKhungKhoa { get; set; }
    public int? SoLichDoiLich { get; set; }
    public bool CoTheHuy => TrangThai == ClinicBookingStatuses.DonChoDuyet;
}

public class BacSiKetQuaDonBaoBan
{
    public bool ThanhCong { get; set; }
    public string Message { get; set; } = string.Empty;
}
