using System.Globalization;

namespace Website_DatLichPhongKham.Models;

// Dữ liệu cho trang Views/DichVu/dichvu.cshtml
public class DichVuPageViewModel
{
    // Loại đang lọc (null = tất cả)
    public string? LoaiDangChon { get; set; }

    // Tổng số dịch vụ đang hoạt động (số ở nút "Tất cả dịch vụ")
    public int TongSoDichVu { get; set; }

    // Các loại thực tế có trong CSDL, kèm số dịch vụ đang hoạt động của từng loại
    public List<LoaiDichVuItem> DanhSachLoai { get; set; } = new();

    // Dịch vụ sau khi lọc
    public List<DichVuItem> DichVus { get; set; } = new();
}

public class LoaiDichVuItem
{
    public string Ten { get; set; } = string.Empty;
    public int SoLuong { get; set; }
}

public class DichVuItem
{
    public int Id { get; set; }
    public string TenDichVu { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
    public decimal GiaKham { get; set; }

    // 300000 -> "300.000" (không phụ thuộc culture của máy chủ)
    public string GiaHienThi =>
        GiaKham.ToString("#,##0", CultureInfo.InvariantCulture).Replace(',', '.');

    // Giá nguyên số, dùng cho data-price để JS sắp xếp
    public string GiaSapXep =>
        decimal.Truncate(GiaKham).ToString(CultureInfo.InvariantCulture);
}
