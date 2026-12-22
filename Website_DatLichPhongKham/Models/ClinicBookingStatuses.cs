namespace Website_DatLichPhongKham.Models;

public static class ClinicBookingStatuses
{
    // Trạng thái KhungGio
    public const string KhungGioTrong = "Trong";   // còn trống, cho đặt
    public const string KhungGioDaDat = "DaDat";   // đã có lịch hẹn
    public const string KhungGioKhoa = "Khoa";     // bác sĩ báo nghỉ / bận đột xuất

    public const string CaHoatDong = "HoatDong";
    public const string CaNghi = "Nghi";

    public const string CaSang = "Sang";
    public const string CaChieu = "Chieu";

    public const string LichDaXacNhan = "DaXacNhan";
    public const string LichDaHuy = "DaHuy";
    public const string LichChoDoiLich = "ChoDoiLich";
    public const string LichDaCheckIn = "DaCheckIn";
    public const string LichDaKham = "DaKham";
    public const string LichVangMat = "VangMat";

    // Chỉ dùng làm mã bộ lọc trên trang quản trị (không ghi DB).
    public const string BoLocDaQua = "DaQua";
    public const string BoLocTatCaNgay = "tatca";


    // ThongBao. Nếu DB có CHECK constraint cho Kenh/Loai/TrangThaiGui thì sửa 5 hằng này cho khớp.
    public const string ThongBaoKenhEmail = "Email";
    public const string ThongBaoLoaiDoiLich = "DoiLich";
    public const string ThongBaoChoGui = "ChoGui";
    public const string ThongBaoDaGui = "DaGui";
    public const string ThongBaoLoi = "Loi";

    // Trạng thái DonBaoBan
    public const string DonChoDuyet = "ChoDuyet";
    public const string DonDaDuyet = "DaDuyet";
    public const string DonTuChoi = "TuChoi";
    public const string DonDaHuy = "DaHuy";

    public const string DeXuatChoPhanHoi = "ChoPhanHoi";
    public const string DeXuatHetHan = "HetHan";
    public const string DeXuatTuChoi = "TuChoi";
    public const string DeXuatDaChapNhan = "DaChapNhan";
    public const string DeXuatDaChuyenLich = "DaChuyenLich";
    public const string DeXuatDaDong = "DaDong";
}

// Nhãn hiển thị + điều kiện check-in / "Đã qua". Dùng chung trang bệnh nhân và trang quản trị.
public static class LichHenHienThi
{
    public const string LoaiOk = "ok";
    public const string LoaiCho = "wait";
    public const string LoaiHuy = "cancel";
    public const string LoaiDaQua = "past";
    public const string LoaiCheckIn = "checkin";
    public const string LoaiDaKham = "done";

    public static bool LaDaQua(DateOnly ngayLam, TimeOnly gioKetThuc, DateTime nowVn) =>
        ngayLam.ToDateTime(gioKetThuc) <= nowVn;

    public static bool DuocCheckIn(string trangThaiDb, DateOnly ngayLam, TimeOnly gioKetThuc, DateTime nowVn) =>
        trangThaiDb == ClinicBookingStatuses.LichDaXacNhan
        && ngayLam == DateOnly.FromDateTime(nowVn)
        && gioKetThuc > TimeOnly.FromDateTime(nowVn);

    // Trang bệnh nhân: DaHuy → DaCheckIn → quá giờ → còn lại.
    public static (string Nhan, string Loai) PhanLoaiBenhNhan(string trangThaiDb, DateOnly ngayLam, TimeOnly gioKetThuc, DateTime nowVn)
    {
        if (trangThaiDb == ClinicBookingStatuses.LichDaHuy)
        {
            return ("Đã hủy", LoaiHuy);
        }

        if (trangThaiDb == ClinicBookingStatuses.LichDaCheckIn)
        {
            return ("Đã Check-in", LoaiCheckIn);
        }

        if (LaDaQua(ngayLam, gioKetThuc, nowVn))
        {
            return ("Đã qua", LoaiDaQua);
        }

        if (trangThaiDb == ClinicBookingStatuses.LichDaXacNhan)
        {
            return ("Đã xác nhận", LoaiOk);
        }

        if (trangThaiDb == ClinicBookingStatuses.LichChoDoiLich)
        {
            return ("Chờ đổi lịch", LoaiCho);
        }

        return (trangThaiDb, LoaiCho);
    }

    // Trang quản trị: ChoDoiLich giữ nhãn riêng; chỉ DaXacNhan quá giờ mới thành "Đã qua".
    public static (string Nhan, string Loai) PhanLoaiQuanTri(string trangThaiDb, DateOnly ngayLam, TimeOnly gioKetThuc, DateTime nowVn)
    {
        if (trangThaiDb == ClinicBookingStatuses.LichDaHuy)
        {
            return ("Đã hủy", LoaiHuy);
        }

        if (trangThaiDb == ClinicBookingStatuses.LichDaCheckIn)
        {
            return ("Đã Check-in", LoaiCheckIn);
        }

        if (trangThaiDb == ClinicBookingStatuses.LichDaKham)
        {
            return ("Đã khám", LoaiDaKham);
        }

        if (trangThaiDb == ClinicBookingStatuses.LichChoDoiLich)
        {
            return ("Chờ đổi lịch", LoaiCho);
        }

        if (trangThaiDb == ClinicBookingStatuses.LichDaXacNhan && LaDaQua(ngayLam, gioKetThuc, nowVn))
        {
            return ("Đã qua", LoaiDaQua);
        }

        if (trangThaiDb == ClinicBookingStatuses.LichDaXacNhan)
        {
            return ("Đã xác nhận", LoaiOk);
        }

        return (trangThaiDb, LoaiCho);
    }

    public static string NhanDeXuat(string trangThai) => trangThai switch
    {
        ClinicBookingStatuses.DeXuatChoPhanHoi => "Chờ phản hồi",
        ClinicBookingStatuses.DeXuatHetHan => "Hết hạn",
        ClinicBookingStatuses.DeXuatTuChoi => "Từ chối",
        ClinicBookingStatuses.DeXuatDaChapNhan => "Đã chấp nhận",
        ClinicBookingStatuses.DeXuatDaChuyenLich => "Đã chuyển lịch",
        ClinicBookingStatuses.DeXuatDaDong => "Đã đóng",
        _ => trangThai
    };
}

// Nhãn + loại màu cho đơn báo bận. Dùng chung trang bác sĩ và trang quản trị.
public static class DonBaoBanHienThi
{
    public static (string Nhan, string Loai) PhanLoai(string trangThai) => trangThai switch
    {
        ClinicBookingStatuses.DonChoDuyet => ("Chờ duyệt", LichHenHienThi.LoaiCho),
        ClinicBookingStatuses.DonDaDuyet => ("Đã duyệt", LichHenHienThi.LoaiOk),
        ClinicBookingStatuses.DonTuChoi => ("Từ chối", LichHenHienThi.LoaiHuy),
        ClinicBookingStatuses.DonDaHuy => ("Đã hủy", LichHenHienThi.LoaiDaQua),
        _ => (trangThai, LichHenHienThi.LoaiCho)
    };
}