using System.ComponentModel.DataAnnotations;
using Website_DatLichPhongKham.Data;

namespace Website_DatLichPhongKham.Models;

// Dữ liệu cho trang datLich.cshtml và partial _ChonLich.cshtml
public class DatLichPageViewModel
{
    // Lỗi nặng: không hiển thị được form (thiếu dịch vụ, không có bác sĩ...)
    public string? ErrorMessage { get; set; }

    // Lỗi khi bấm "Xác nhận Đặt lịch" (giờ đã bị đặt, thiếu thông tin...)
    public string? FormError { get; set; }

    // Dịch vụ + bác sĩ đang chọn
    public int MaDichVu { get; set; }
    public int MaBacSi { get; set; }
    public string TenDichVu { get; set; } = string.Empty;
    public decimal GiaKham { get; set; }
    public string TenBacSi { get; set; } = string.Empty;
    public string HocVi { get; set; } = string.Empty;
    public string? AnhBacSi { get; set; }
    public string DiaDiem { get; set; } = string.Empty;

    // Danh sách bác sĩ cùng làm dịch vụ này (cho cửa sổ "Thay đổi")
    public List<BacSiDichVu> DanhSachBacSi { get; set; } = new();

   
    public string? MoTaTinhTrang { get; set; }

    // Lịch khám (ngày dạng yyyy-MM-dd)
    public string SelectedDate { get; set; } = string.Empty;
    public string TuanBatDau { get; set; } = string.Empty;
    public string TuanTruoc { get; set; } = string.Empty;
    public string TuanSau { get; set; } = string.Empty;
    public bool CoTheLuiTuan { get; set; }
    public string MonthLabel { get; set; } = string.Empty;
    public List<NgayKhamItem> Days { get; set; } = new();
    public List<KhungGioItem> MorningSlots { get; set; } = new();
    public List<KhungGioItem> AfternoonSlots { get; set; } = new();
}

public class NgayKhamItem
{
    public string Date { get; set; } = string.Empty;
    public string WeekdayLabel { get; set; } = string.Empty;
    public int DayNumber { get; set; }
    public bool Selected { get; set; }
}

public class KhungGioItem
{
    public int Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public bool Available { get; set; }
}

// Dữ liệu form "Xác nhận Đặt lịch"
public class DatLichRequest
{
    public int MaDichVu { get; set; }
    public int MaBacSi { get; set; }
    public int MaKhungGio { get; set; }

    // Để hiển thị lại đúng tuần/ngày nếu đặt lịch bị lỗi
    public string? Ngay { get; set; }
    public string? TuanBatDau { get; set; }

    [StringLength(255, ErrorMessage = "Mô tả tình trạng không được vượt quá 255 ký tự.")]
    public string? MoTaTinhTrang { get; set; }
}