using System.ComponentModel.DataAnnotations;

namespace Website_DatLichPhongKham.Models;

// Dữ liệu cho trang Views/BenhNhan/Index.cshtml
public class BenhNhanIndexViewModel
{
    public ThongTinBenhNhanViewModel ThongTin { get; set; } = new();
    public List<LichHenBenhNhanViewModel> LichSapToi { get; set; } = new();
    public List<LichHenBenhNhanViewModel> LichSu { get; set; } = new();

    // Lấy từ appsettings (ClinicInfo), không hardcode
    public string DiaDiemKham { get; set; } = string.Empty;
    public string HotlineText { get; set; } = string.Empty;
    public string HotlineDialNumber { get; set; } = string.Empty;

    // Ngày hôm nay (yyyy-MM-dd, giờ VN) để đặt min cho ô chọn ngày đổi lịch
    public string HomNay { get; set; } = string.Empty;

    // Thông báo sau thao tác (đi qua TempData)
    public string? ThongBao { get; set; }
    public string? ThongBaoLoi { get; set; }

    // Có giá trị khi đang mở phần "Đổi lịch" (Index?doiLich=...)
    public DoiLichViewModel? DoiLich { get; set; }

    // Form "Sửa hồ sơ": điền sẵn khi mở trang, giữ dữ liệu đã nhập khi bị lỗi
    public CapNhatThongTinRequest FormSua { get; set; } = new();
    public bool MoModalSua { get; set; }
}

public class DoiLichViewModel
{
    public int MaLichHen { get; set; }
    public string Nhan { get; set; } = string.Empty;       // "#12 (13:30 11/11/2026)"
    public string TenDichVu { get; set; } = string.Empty;
    public int MaBacSiChon { get; set; }
    public string TenBacSi { get; set; } = string.Empty;
    public List<BacSiDoiLichItem> BacSis { get; set; } = new();
    public string NgayChon { get; set; } = string.Empty;   // yyyy-MM-dd, rỗng nếu chưa chọn
    public string? Loi { get; set; }
    public List<KhungGioTrongItem> KhungGios { get; set; } = new();
}

public class BacSiDoiLichItem
{
    public int Id { get; set; }
    public string TenHienThi { get; set; } = string.Empty;
}

// Thông tin hiển thị của bệnh nhân (BenhNhan + Account)
public class ThongTinBenhNhanViewModel
{
    public int MaBenhNhan { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public DateOnly NgaySinh { get; set; }
    public string GioiTinh { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
}

public class LichHenBenhNhanViewModel
{
    public int MaLichHen { get; set; }
    public string TenDichVu { get; set; } = string.Empty;
    public string TenBacSi { get; set; } = string.Empty;
    public string HocVi { get; set; } = string.Empty;
    public DateOnly NgayKham { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public decimal GiaKham { get; set; }
    public string? MoTaTinhTrang { get; set; }
    public string? LyDoHuy { get; set; }

    // Tính ở controller từ TrangThai + thời gian, View chỉ đọc
    public bool CoTheHuy { get; set; }
    public bool CoTheDoi { get; set; }
    public string NhanTrangThai { get; set; } = string.Empty;
    public string LoaiTrangThai { get; set; } = string.Empty; // ok | wait | cancel | past | checkin
}

// Form "Sửa hồ sơ". ID bệnh nhân KHÔNG nằm ở đây: lấy từ claim.
public class CapNhatThongTinRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(50, ErrorMessage = "Họ tên tối đa 50 ký tự.")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập ngày sinh.")]
    public DateOnly? NgaySinh { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn giới tính.")]
    [StringLength(10, ErrorMessage = "Giới tính tối đa 10 ký tự.")]
    public string GioiTinh { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
    [StringLength(100, ErrorMessage = "Địa chỉ tối đa 100 ký tự.")]
    public string DiaChi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    // Cùng quy tắc với DatLichRequest
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^[0-9+\s]{8,15}$", ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string SoDienThoai { get; set; } = string.Empty;
}

public class HuyLichHenRequest
{
    public int MaLichHen { get; set; }

    [StringLength(255, ErrorMessage = "Lý do hủy tối đa 255 ký tự.")]
    public string? LyDoHuy { get; set; }
}

public class DoiLichHenRequest
{
    public int MaLichHen { get; set; }
    public int MaKhungGioMoi { get; set; }
    public int? MaBacSiMoi { get; set; }

    // Chỉ để quay lại đúng ngày đang chọn khi đổi lịch bị lỗi
    public string? NgayDoi { get; set; }
}

public class KhungGioTrongItem
{
    public int Id { get; set; }
    public string Gio { get; set; } = string.Empty;   // "08:30"
    public string Buoi { get; set; } = string.Empty;  // "Sáng" | "Chiều"
}