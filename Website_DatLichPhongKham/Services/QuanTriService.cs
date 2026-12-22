using Microsoft.EntityFrameworkCore;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Services;

// Nghiệp vụ trang quản lý lịch hẹn / tiếp đón. Controller chỉ gọi service.
public class QuanTriService
{


    private readonly QlDatLichPhongKhamContext _context;

    public QuanTriService(QlDatLichPhongKhamContext context)
    {
        _context = context;
    }

    public async Task<QuanLyLichHenPageViewModel> LayDanhSachAsync(string? ngay, string? trangThai, string? q, int trang)
    {
        DateTime now = ClinicTime.NowVn();
        DateOnly homNay = ClinicTime.TodayVn();
        TimeOnly gioNow = TimeOnly.FromDateTime(now);

        bool locTatCaNgay = string.Equals(ngay, ClinicBookingStatuses.BoLocTatCaNgay, StringComparison.OrdinalIgnoreCase);
        DateOnly? ngayLoc = null;
        string ngayParam;

        if (locTatCaNgay)
        {
            ngayParam = ClinicBookingStatuses.BoLocTatCaNgay;
        }
        else if (DateOnly.TryParse(ngay, out DateOnly ngayParse))
        {
            ngayLoc = ngayParse;
            ngayParam = ngayParse.ToString("yyyy-MM-dd");
        }
        else
        {
            ngayLoc = homNay;
            ngayParam = homNay.ToString("yyyy-MM-dd");
        }

        string? tuKhoa = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        string? locTrangThai = string.IsNullOrWhiteSpace(trangThai) ? null : trangThai.Trim();
        if (trang < 1)
        {
            trang = 1;
        }

        IQueryable<LichHen> theoNgay = _context.LichHens.AsNoTracking();
        if (ngayLoc.HasValue)
        {
            DateOnly n = ngayLoc.Value;
            theoNgay = theoNgay.Where(l => l.MaKhungGioNavigation.MaCaNavigation.NgayLam == n);
        }

        int soTong = await theoNgay.CountAsync();
        int soDaCheckIn = await theoNgay.CountAsync(l => l.TrangThai == ClinicBookingStatuses.LichDaCheckIn);
        int soDaKham = await theoNgay.CountAsync(l => l.TrangThai == ClinicBookingStatuses.LichDaKham);
        int soDaHuy = await theoNgay.CountAsync(l => l.TrangThai == ClinicBookingStatuses.LichDaHuy);
        int soChoDoiLich = await theoNgay.CountAsync(l => l.TrangThai == ClinicBookingStatuses.LichChoDoiLich);
        int soDaQua = await theoNgay.CountAsync(l =>
            l.TrangThai == ClinicBookingStatuses.LichDaXacNhan
            && (l.MaKhungGioNavigation.MaCaNavigation.NgayLam < homNay
                || (l.MaKhungGioNavigation.MaCaNavigation.NgayLam == homNay
                    && l.MaKhungGioNavigation.GioKetThuc <= gioNow)));
        int soDaXacNhan = await theoNgay.CountAsync(l =>
            l.TrangThai == ClinicBookingStatuses.LichDaXacNhan
            && (l.MaKhungGioNavigation.MaCaNavigation.NgayLam > homNay
                || (l.MaKhungGioNavigation.MaCaNavigation.NgayLam == homNay
                    && l.MaKhungGioNavigation.GioKetThuc > gioNow)));

        IQueryable<LichHen> ds = theoNgay;

        if (locTrangThai == ClinicBookingStatuses.LichDaXacNhan)
        {
            ds = ds.Where(l =>
                l.TrangThai == ClinicBookingStatuses.LichDaXacNhan
                && (l.MaKhungGioNavigation.MaCaNavigation.NgayLam > homNay
                    || (l.MaKhungGioNavigation.MaCaNavigation.NgayLam == homNay
                        && l.MaKhungGioNavigation.GioKetThuc > gioNow)));
        }
        else if (locTrangThai == ClinicBookingStatuses.BoLocDaQua)
        {
            ds = ds.Where(l =>
                l.TrangThai == ClinicBookingStatuses.LichDaXacNhan
                && (l.MaKhungGioNavigation.MaCaNavigation.NgayLam < homNay
                    || (l.MaKhungGioNavigation.MaCaNavigation.NgayLam == homNay
                        && l.MaKhungGioNavigation.GioKetThuc <= gioNow)));
        }
        else if (locTrangThai == ClinicBookingStatuses.LichDaCheckIn
                 || locTrangThai == ClinicBookingStatuses.LichDaKham
                 || locTrangThai == ClinicBookingStatuses.LichChoDoiLich
                 || locTrangThai == ClinicBookingStatuses.LichDaHuy)
        {
            ds = ds.Where(l => l.TrangThai == locTrangThai);
        }

        if (tuKhoa != null)
        {
            string chuoiMa = tuKhoa.TrimStart('#');
            bool coMa = int.TryParse(chuoiMa, out int maHen);
            ds = ds.Where(l =>
                (coMa && l.Id == maHen)
                || l.MaBenhNhanNavigation.HoTen.Contains(tuKhoa)
                || l.MaBenhNhanNavigation.MaTaiKhoanNavigation.SoDienThoai.Contains(chuoiMa));
        }

        ds = locTatCaNgay
            ? ds.OrderByDescending(l => l.MaKhungGioNavigation.MaCaNavigation.NgayLam)
                .ThenByDescending(l => l.MaKhungGioNavigation.GioBatDau)
            : ds.OrderBy(l => l.MaKhungGioNavigation.GioBatDau)
                .ThenBy(l => l.Id);

        int tongBanGhi = await ds.CountAsync();
        int kichThuoc = QuanLyLichHenPageViewModel.KichThuocTrangMacDinh;
        int tongTrang = tongBanGhi == 0 ? 1 : (int)Math.Ceiling(tongBanGhi / (double)kichThuoc);
        if (trang > tongTrang)
        {
            trang = tongTrang;
        }

        var rowsDb = await ds
            .Skip((trang - 1) * kichThuoc)
            .Take(kichThuoc)
            .Select(l => new
            {
                l.Id,
                l.MaBenhNhan,
                NgayKham = l.MaKhungGioNavigation.MaCaNavigation.NgayLam,
                l.MaKhungGioNavigation.GioBatDau,
                l.MaKhungGioNavigation.GioKetThuc,
                TenBenhNhan = l.MaBenhNhanNavigation.HoTen,
                SoDienThoai = l.MaBenhNhanNavigation.MaTaiKhoanNavigation.SoDienThoai,
                GioiTinh = l.MaBenhNhanNavigation.GioiTinh,
                NgaySinh = l.MaBenhNhanNavigation.NgaySinh,
                TenDichVu = l.MaBacSiDichVuNavigation.MaDichVuNavigation.TenDichVu,
                TenBacSi = l.MaBacSiDichVuNavigation.MaBacSiNavigation.HoTen,
                HocVi = l.MaBacSiDichVuNavigation.MaBacSiNavigation.HocVi,
                l.TrangThai
            })
            .ToListAsync();

        List<LichHenQuanTriRow> rows = rowsDb.Select(r =>
        {
            (string nhan, string loai) = LichHenHienThi.PhanLoaiQuanTri(r.TrangThai, r.NgayKham, r.GioKetThuc, now);
            return new LichHenQuanTriRow
            {
                MaLichHen = r.Id,
                MaBenhNhan = r.MaBenhNhan,
                NgayKham = r.NgayKham,
                GioBatDau = r.GioBatDau,
                GioKetThuc = r.GioKetThuc,
                TenBenhNhan = r.TenBenhNhan,
                SoDienThoai = r.SoDienThoai,
                GioiTinh = r.GioiTinh,
                Tuoi = TinhTuoi(r.NgaySinh, homNay),
                TenDichVu = r.TenDichVu,
                TenBacSi = r.TenBacSi,
                HocVi = r.HocVi,
                TrangThaiDb = r.TrangThai,
                NhanTrangThai = nhan,
                LoaiTrangThai = loai,
                HienCheckIn = LichHenHienThi.DuocCheckIn(r.TrangThai, r.NgayKham, r.GioKetThuc, now),
                HienDeXuat = r.TrangThai == ClinicBookingStatuses.LichChoDoiLich
            };
        }).ToList();

        return new QuanLyLichHenPageViewModel
        {
            HomNay = homNay,
            LocTatCaNgay = locTatCaNgay,
            NgayLoc = ngayLoc,
            NgayParam = ngayParam,
            TrangThai = locTrangThai,
            TuKhoa = tuKhoa,
            Trang = trang,
            TongTrang = tongTrang,
            TongBanGhi = tongBanGhi,
            KichThuocTrang = kichThuoc,
            SoTong = soTong,
            SoDaXacNhan = soDaXacNhan,
            SoDaQua = soDaQua,
            SoDaCheckIn = soDaCheckIn,
            SoDaKham = soDaKham,
            SoChoDoiLich = soChoDoiLich,
            SoDaHuy = soDaHuy,
            Rows = rows
        };
    }

    public async Task<HoSoBenhNhanQuanTriViewModel?> LayHoSoBenhNhanAsync(int maBenhNhan)
    {
        return await _context.BenhNhans
            .AsNoTracking()
            .Where(b => b.Id == maBenhNhan)
            .Select(b => new HoSoBenhNhanQuanTriViewModel
            {
                MaBenhNhan = b.Id,
                HoTen = b.HoTen,
                NgaySinh = b.NgaySinh,
                GioiTinh = b.GioiTinh,
                DiaChi = b.DiaChi,
                Email = b.MaTaiKhoanNavigation.Email,
                SoDienThoai = b.MaTaiKhoanNavigation.SoDienThoai
            })
            .FirstOrDefaultAsync();
    }

    public async Task<List<DeXuatDoiLichItem>> LayDeXuatTheoLichHenAsync(int maLichHen)
    {
        var rows = await _context.DeXuatDoiLiches
            .AsNoTracking()
            .Where(d => d.MaLichHenCu == maLichHen)
            .OrderByDescending(d => d.HetHan)
            .ThenByDescending(d => d.Id)
            .Select(d => new
            {
                d.Id,
                NgayMoi = d.MaKhungGioMoiNavigation.MaCaNavigation.NgayLam,
                d.MaKhungGioMoiNavigation.GioBatDau,
                d.MaKhungGioMoiNavigation.GioKetThuc,
                TenBacSi = d.MaBacSiDichVuMoiNavigation.MaBacSiNavigation.HoTen,
                HocVi = d.MaBacSiDichVuMoiNavigation.MaBacSiNavigation.HocVi,
                d.HetHan,
                d.TrangThai
            })
            .ToListAsync();

        return rows.Select(d => new DeXuatDoiLichItem
        {
            Id = d.Id,
            NgayMoi = d.NgayMoi,
            GioBatDau = d.GioBatDau,
            GioKetThuc = d.GioKetThuc,
            TenBacSi = d.TenBacSi,
            HocVi = d.HocVi,
            HetHan = d.HetHan,
            TrangThai = d.TrangThai,
            NhanTrangThai = LichHenHienThi.NhanDeXuat(d.TrangThai)
        }).ToList();
    }

    public async Task<bool> TonTaiLichHenAsync(int maLichHen) =>
        await _context.LichHens.AsNoTracking().AnyAsync(l => l.Id == maLichHen);

    public async Task<KetQuaCheckIn> CheckInAsync(int maLichHen)
    {
        DateTime now = ClinicTime.NowVn();
        DateOnly homNay = DateOnly.FromDateTime(now);
        TimeOnly gioNow = TimeOnly.FromDateTime(now);

        int soDong = await _context.LichHens
            .Where(l => l.Id == maLichHen
                        && l.TrangThai == ClinicBookingStatuses.LichDaXacNhan
                        && l.MaKhungGioNavigation.MaCaNavigation.NgayLam == homNay
                        && l.MaKhungGioNavigation.GioKetThuc > gioNow)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.TrangThai, ClinicBookingStatuses.LichDaCheckIn));

        if (soDong > 0)
        {
            return new KetQuaCheckIn { ThanhCong = true, Message = "Đã check-in thành công." };
        }

        var lich = await _context.LichHens
            .AsNoTracking()
            .Where(l => l.Id == maLichHen)
            .Select(l => new
            {
                l.TrangThai,
                NgayLam = l.MaKhungGioNavigation.MaCaNavigation.NgayLam,
                l.MaKhungGioNavigation.GioKetThuc
            })
            .FirstOrDefaultAsync();

        if (lich == null)
        {
            return new KetQuaCheckIn { Message = "Không tìm thấy lịch hẹn." };
        }

        if (lich.TrangThai == ClinicBookingStatuses.LichDaHuy)
        {
            return new KetQuaCheckIn { Message = "Lịch hẹn đã bị hủy." };
        }

        if (lich.TrangThai == ClinicBookingStatuses.LichChoDoiLich)
        {
            return new KetQuaCheckIn { Message = "Lịch hẹn đang chờ đổi lịch." };
        }

        if (lich.TrangThai == ClinicBookingStatuses.LichDaCheckIn)
        {
            return new KetQuaCheckIn { Message = "Lịch hẹn đã check-in trước đó." };
        }

        if (lich.TrangThai == ClinicBookingStatuses.LichDaXacNhan)
        {
            if (lich.NgayLam > homNay)
            {
                return new KetQuaCheckIn { Message = "Chưa đến ngày khám." };
            }

            return new KetQuaCheckIn { Message = "Đã qua giờ kết thúc, không thể check-in." };
        }

        return new KetQuaCheckIn { Message = "Trạng thái không hợp lệ để check-in." };
    }

    private static int TinhTuoi(DateOnly ngaySinh, DateOnly homNay)
    {
        int tuoi = homNay.Year - ngaySinh.Year;
        if (homNay < ngaySinh.AddYears(tuoi))
        {
            tuoi--;
        }

        return Math.Max(0, tuoi);
    }


}