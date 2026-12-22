using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Website_DatLichPhongKham.Models;

public class BacSiOption
{
    public int Id { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string HocVi { get; set; } = string.Empty;
    public string? AnhDaiDien { get; set; }

    // Ảnh lưu trong DB dạng "img/ten.png" (đường dẫn tương đối) -> thêm "/" để đúng ở mọi URL.
    public string AnhHienThi =>
        string.IsNullOrWhiteSpace(AnhDaiDien)
            ? "/img/default_img_doctor.png"
            : "/" + AnhDaiDien.TrimStart('/');
}

public class KhungGioQuanTriItem
{
    public int Id { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string TrangThaiDb { get; set; } = string.Empty;

    // Phần dưới do service điền
    public string? TenBenhNhan { get; set; }
    public string? TenDichVu { get; set; }
    public string? TrangThaiLich { get; set; }
}

public class CaLamViecItem
{
    public int Id { get; set; }
    public int MaBacSi { get; set; }
    public string LoaiCa { get; set; } = string.Empty;
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public List<KhungGioQuanTriItem> KhungGios { get; set; } = new();

    public bool LaCaNghi => TrangThai == ClinicBookingStatuses.CaNghi;

    public string NhanLoaiCa => LoaiCa switch
    {
        ClinicBookingStatuses.CaSang => "Sáng",
        ClinicBookingStatuses.CaChieu => "Chiều",
        _ => LoaiCa
    };
}

public class BacSiLichRow
{
    public BacSiOption BacSi { get; set; } = null!;
    public List<CaLamViecItem> Cas { get; set; } = new();
}

public class LichLamViecPageViewModel
{
    private static readonly string[] Thu =
        { "Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };

    // Nghỉ trưa cố định 12:00 - 13:30 (tính bằng phút từ 00:00)
    public const int NghiTruaBatDauPhut = 12 * 60;
    public const int NghiTruaKetThucPhut = 13 * 60 + 30;

    

    public DateOnly Ngay { get; set; }
    public DateOnly HomNay { get; set; }
    public int? MaBacSi { get; set; }
    public string? TuKhoa { get; set; }

    public List<BacSiOption> DanhSachBacSi { get; set; } = new();
    public List<BacSiLichRow> Rows { get; set; } = new();

    // Khoảng giờ hiển thị trên trục thời gian (phút từ 00:00, luôn là bội số của 60)
    public int ViewBatDauPhut { get; set; } = 8 * 60;
    public int ViewKetThucPhut { get; set; } = 18 * 60;

    public int SoKhungTrong { get; set; }
    public int SoKhungDaDat { get; set; }
    public int SoKhungKhoa { get; set; }

    public TaoCaViewModel TaoCa { get; set; } = new();

    public static readonly TimeOnly GioKetThucNgay = new(17, 1);

    public DateOnly NgayToiThieuTaoCa =>
    TimeOnly.FromDateTime(ClinicTime.NowVn()) >= GioKetThucNgay
        ? HomNay.AddDays(1)
        : HomNay;

    public DateOnly NgayTruoc => Ngay.AddDays(-1);
    public DateOnly NgaySau => Ngay.AddDays(1);
    public bool LaHomNay => Ngay == HomNay;
    public string NgayHienThi => $"{Thu[(int)Ngay.DayOfWeek]}, {Ngay:dd/MM/yyyy}";
    public int TongPhut => ViewKetThucPhut - ViewBatDauPhut;

    public IEnumerable<int> CacGio()
    {
        for (int p = ViewBatDauPhut; p < ViewKetThucPhut; p += 60)
        {
            yield return p / 60;
        }
    }

    public bool GioNamTrongNghiTrua(int gio) =>
        gio * 60 < NghiTruaKetThucPhut && gio * 60 + 60 > NghiTruaBatDauPhut;

    private static string Pct(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    public string StyleNghiTrua()
    {
        double left = (NghiTruaBatDauPhut - ViewBatDauPhut) * 100.0 / TongPhut;
        double width = (NghiTruaKetThucPhut - NghiTruaBatDauPhut) * 100.0 / TongPhut;
        return $"left:{Pct(left)}%;width:{Pct(width)}%";
    }

    public string StyleKhung(KhungGioQuanTriItem k)
    {
        double left = (ToPhut(k.GioBatDau) - ViewBatDauPhut) * 100.0 / TongPhut;
        double width = (ToPhut(k.GioKetThuc) - ToPhut(k.GioBatDau)) * 100.0 / TongPhut;
        return $"left:calc({Pct(left)}% + 1px);width:calc({Pct(width)}% - 2px)";
    }

    public string StyleGioTrenLuoi(int gio) =>
        $"left:{Pct((gio * 60 - ViewBatDauPhut) * 100.0 / TongPhut)}%";

    public static int ToPhut(TimeOnly t) => t.Hour * 60 + t.Minute;
}

//Dữ liệu modal "Tạo ca làm việc" =====
// Không có trường phòng khám / phòng thủ thuật (theo yêu cầu).
public class TaoCaViewModel : IValidatableObject
{
    public const int ThoiLuongKhungPhut = 30;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn bác sĩ.")]
    public int MaBacSi { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày làm việc.")]
    public DateOnly? NgayLam { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn loại ca.")]
    public string? LoaiCa { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giờ bắt đầu.")]
    public TimeOnly? GioBatDau { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giờ kết thúc.")]
    public TimeOnly? GioKetThuc { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn trạng thái ca.")]
    public string? TrangThai { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {

        DateTime nowVn = ClinicTime.NowVn();
        DateOnly homNay = DateOnly.FromDateTime(nowVn);
        TimeOnly gioHienTai = TimeOnly.FromDateTime(nowVn);

        if (NgayLam.HasValue)
        {
            if (NgayLam.Value < homNay)
            {
                yield return new ValidationResult("Không thể tạo ca cho ngày trong quá khứ.", new[] { nameof(NgayLam) });
            }
            else if (NgayLam.Value == homNay)
            {
                if (gioHienTai >= LichLamViecPageViewModel.GioKetThucNgay)
                {
                    yield return new ValidationResult(
                        "Đã qua giờ làm việc hôm nay (17:30), vui lòng chọn từ ngày hôm sau.",
                        new[] { nameof(NgayLam) });
                }
                else if (GioBatDau.HasValue && GioBatDau.Value <= gioHienTai)
                {
                    yield return new ValidationResult(
                        "Không thể tạo ca làm việc trước thời gian hiện tại.",
                        new[] { nameof(GioBatDau) });
                }
            }
        }

        if (!string.IsNullOrEmpty(LoaiCa) &&
            LoaiCa != ClinicBookingStatuses.CaSang && LoaiCa != ClinicBookingStatuses.CaChieu)
        {
            yield return new ValidationResult("Loại ca không hợp lệ.", new[] { nameof(LoaiCa) });
        }

        if (!string.IsNullOrEmpty(TrangThai) &&
            TrangThai != ClinicBookingStatuses.CaHoatDong && TrangThai != ClinicBookingStatuses.CaNghi)
        {
            yield return new ValidationResult("Trạng thái ca không hợp lệ.", new[] { nameof(TrangThai) });
        }

        if (GioBatDau.HasValue && GioKetThuc.HasValue)
        {
            int bd = ToPhut(GioBatDau.Value);
            int kt = ToPhut(GioKetThuc.Value);
            if (kt <= bd)
            {
                yield return new ValidationResult("Giờ kết thúc phải lớn hơn giờ bắt đầu.", new[] { nameof(GioKetThuc) });
            }
            else if (kt - bd < ThoiLuongKhungPhut)
            {
                yield return new ValidationResult(
                    $"Ca làm việc phải dài ít nhất {ThoiLuongKhungPhut} phút.", new[] { nameof(GioKetThuc) });
            }
        }

        if (NgayLam.HasValue && NgayLam.Value < ClinicTime.TodayVn())
        {
            yield return new ValidationResult("Không thể tạo ca cho ngày trong quá khứ.", new[] { nameof(NgayLam) });
        }
    }

    public static int ToPhut(TimeOnly t) => t.Hour * 60 + t.Minute;
}

public class KetQuaTaoCa
{
    public bool ThanhCong { get; set; }
    public string Message { get; set; } = string.Empty;
    public int SoKhungGio { get; set; }
}

public class QuanLyLichHenPageViewModel
{
    public const int KichThuocTrangMacDinh = 10;

    public DateOnly HomNay { get; set; }
    public bool LocTatCaNgay { get; set; }
    public DateOnly? NgayLoc { get; set; }
    public string NgayParam { get; set; } = string.Empty;
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
    public int Trang { get; set; } = 1;
    public int TongTrang { get; set; }
    public int TongBanGhi { get; set; }
    public int KichThuocTrang { get; set; } = KichThuocTrangMacDinh;

    public int SoTong { get; set; }
    public int SoDaXacNhan { get; set; }
    public int SoDaQua { get; set; }
    public int SoDaCheckIn { get; set; }
    public int SoDaKham { get; set; }
    public int SoChoDoiLich { get; set; }
    public int SoDaHuy { get; set; }

    public string? ThongBao { get; set; }
    public string? ThongBaoLoi { get; set; }

    public List<LichHenQuanTriRow> Rows { get; set; } = new();

    public string TieuDeNgay => LocTatCaNgay
        ? "Tất cả ngày"
        : NgayLoc.HasValue
            ? NgayLoc.Value.ToString("dd/MM/yyyy")
            : HomNay.ToString("dd/MM/yyyy");
}

public class LichHenQuanTriRow
{
    public int MaLichHen { get; set; }
    public int MaBenhNhan { get; set; }
    public DateOnly NgayKham { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string TenBenhNhan { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string GioiTinh { get; set; } = string.Empty;
    public int Tuoi { get; set; }
    public string TenDichVu { get; set; } = string.Empty;
    public string TenBacSi { get; set; } = string.Empty;
    public string HocVi { get; set; } = string.Empty;
    public string TrangThaiDb { get; set; } = string.Empty;
    public string NhanTrangThai { get; set; } = string.Empty;
    public string LoaiTrangThai { get; set; } = string.Empty;
    public bool HienCheckIn { get; set; }
    public bool HienDeXuat { get; set; }
}

public class HoSoBenhNhanQuanTriViewModel
{
    public int MaBenhNhan { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public DateOnly NgaySinh { get; set; }
    public string GioiTinh { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;

    public string? Ngay { get; set; }
    public string? TrangThai { get; set; }
    public string? Q { get; set; }
    public int Trang { get; set; } = 1;
}

public class KetQuaCheckIn
{
    public bool ThanhCong { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class DeXuatDoiLichItem
{
    public int Id { get; set; }
    public DateOnly NgayMoi { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string TenBacSi { get; set; } = string.Empty;
    public string HocVi { get; set; } = string.Empty;
    public DateTime HetHan { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string NhanTrangThai { get; set; } = string.Empty;
}

// ---- Duyệt đơn báo bận đột xuất của bác sĩ
public class DuyetDonBaoBanPageViewModel
{
    public DateOnly HomNay { get; set; }

    // Bộ lọc đang chọn: ChoDuyet / DaDuyet / TuChoi / DaHuy / "tatca".
    public string TrangThai { get; set; } = ClinicBookingStatuses.DonChoDuyet;

    public int SoChoDuyet { get; set; }
    public int SoDaDuyet { get; set; }
    public int SoTuChoi { get; set; }
    public int SoDaHuy { get; set; }

    public string? ThongBao { get; set; }
    public string? ThongBaoLoi { get; set; }

    public List<DonBaoBanQuanTriRow> Rows { get; set; } = new();
}

public class DonBaoBanQuanTriRow
{
    public int Id { get; set; }
    public int MaBacSi { get; set; }
    public string TenBacSi { get; set; } = string.Empty;
    public string HocVi { get; set; } = string.Empty;
    public DateOnly Ngay { get; set; }
    public TimeOnly GioBatDau { get; set; }
    public TimeOnly GioKetThuc { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public string NhanTrangThai { get; set; } = string.Empty;
    public string LoaiTrangThai { get; set; } = string.Empty;
    public DateTime NgayTao { get; set; }
    public DateTime? NgayXuLy { get; set; }
    public string? LyDoTuChoi { get; set; }

    // Đơn chờ duyệt: số liệu tính trực tiếp lúc xem. Đơn đã duyệt: số liệu đã lưu lúc duyệt.
    public int SoKhungTrong { get; set; }
    public int SoLichAnhHuong { get; set; }
    public int? SoKhungKhoa { get; set; }
    public int? SoLichDoiLich { get; set; }

    public bool CoTheXuLy => TrangThai == ClinicBookingStatuses.DonChoDuyet;
    public string TenHienThi => string.IsNullOrWhiteSpace(HocVi) ? TenBacSi : $"{HocVi} {TenBacSi}";
}

public class KetQuaXuLyDonBaoBan
{
    public bool ThanhCong { get; set; }
    public string Message { get; set; } = string.Empty;
}