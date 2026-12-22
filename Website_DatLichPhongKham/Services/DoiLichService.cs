using Microsoft.EntityFrameworkCore;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Services;

public class DoiLichService
{
    private const string NguoiHuyBenhNhan = "BenhNhan";
    private const string LyDoHuyHetHan = "Quá hạn phản hồi đề xuất đổi lịch";
    private const int DoDaiToken = 64;

    private readonly QlDatLichPhongKhamContext _context;

    public DoiLichService(QlDatLichPhongKhamContext context)
    {
        _context = context;
    }

    private static bool LaTokenHopLe(string? token) =>
        token is { Length: DoDaiToken } && token.All(Uri.IsHexDigit);

    // Xem đề xuất
    public async Task<DoiLichPageViewModel> LayTrangAsync(string? token)
    {
        var model = new DoiLichPageViewModel { Token = token ?? string.Empty };
        if (!LaTokenHopLe(token))
        {
            return model;
        }

        DateTime now = ClinicTime.NowVn();

        var lich = await _context.LichHens
            .AsNoTracking()
            .Where(l => l.TokenDoiLich == token)
            .Select(l => new
            {
                l.Id,
                l.TrangThai,
                l.LyDoHuy,
                TenBenhNhan = l.MaBenhNhanNavigation.HoTen,
                TenDichVu = l.MaBacSiDichVuNavigation.MaDichVuNavigation.TenDichVu,
                TenBacSi = l.MaBacSiDichVuNavigation.MaBacSiNavigation.HoTen,
                HocVi = l.MaBacSiDichVuNavigation.MaBacSiNavigation.HocVi,
                NgayCu = l.MaKhungGioNavigation.MaCaNavigation.NgayLam,
                GioCu = l.MaKhungGioNavigation.GioBatDau,
                GioCuKetThuc = l.MaKhungGioNavigation.GioKetThuc
            })
            .FirstOrDefaultAsync();

        if (lich == null)
        {
            return model;
        }

        model.TenBenhNhan = lich.TenBenhNhan;
        model.TenDichVu = lich.TenDichVu;
        model.TenBacSi = string.IsNullOrWhiteSpace(lich.HocVi) ? lich.TenBacSi : $"{lich.HocVi} {lich.TenBacSi}";
        model.NgayCu = lich.NgayCu;
        model.GioCuBatDau = lich.GioCu;
        model.GioCuKetThuc = lich.GioCuKetThuc;

        // Job nền đã hủy lịch vì quá hạn.
        if (lich.TrangThai == ClinicBookingStatuses.LichDaHuy && lich.LyDoHuy == LyDoHuyHetHan)
        {
            model.TrangThai = DoiLichTrangThaiTrang.HetHan;
            return model;
        }

        if (lich.TrangThai != ClinicBookingStatuses.LichChoDoiLich)
        {
            model.TrangThai = DoiLichTrangThaiTrang.DaXuLy;
            return model;
        }

        var deXuats = await _context.DeXuatDoiLiches
            .AsNoTracking()
            .Where(d => d.MaLichHenCu == lich.Id && d.TrangThai == ClinicBookingStatuses.DeXuatChoPhanHoi)
            .Select(d => new
            {
                d.Id,
                d.HetHan,
                TrangThaiKhung = d.MaKhungGioMoiNavigation.TrangThai,
                TrangThaiCa = d.MaKhungGioMoiNavigation.MaCaNavigation.TrangThai,
                Ngay = d.MaKhungGioMoiNavigation.MaCaNavigation.NgayLam,
                Gio = d.MaKhungGioMoiNavigation.GioBatDau,
                GioKetThuc = d.MaKhungGioMoiNavigation.GioKetThuc
            })
            .ToListAsync();

        // Không còn đề xuất nào còn hạn: bệnh nhân cần liên hệ phòng khám.
        if (!deXuats.Any(d => d.HetHan > now))
        {
            model.TrangThai = DoiLichTrangThaiTrang.HetHan;
            return model;
        }

        model.TrangThai = DoiLichTrangThaiTrang.SanSang;
        model.HanPhanHoi = deXuats.Max(d => d.HetHan);

        // Tình trạng từng khung tính trực tiếp lúc xem, vì khung có thể đã bị người khác chọn.
        model.DeXuats = deXuats
            .OrderBy(d => d.Ngay).ThenBy(d => d.Gio)
            .Select(d =>
            {
                string? lyDo = null;
                if (d.HetHan <= now) lyDo = "Đề xuất đã hết hạn";
                else if (d.TrangThaiCa != ClinicBookingStatuses.CaHoatDong) lyDo = "Ca làm việc không còn nhận lịch";
                else if (d.TrangThaiKhung != ClinicBookingStatuses.KhungGioTrong) lyDo = "Đã có người khác chọn";
                else if (d.Ngay.ToDateTime(d.Gio) <= now) lyDo = "Đã qua giờ";

                return new DoiLichDeXuatItem
                {
                    MaDeXuat = d.Id,
                    Ngay = d.Ngay,
                    GioBatDau = d.Gio,
                    GioKetThuc = d.GioKetThuc,
                    CoTheChon = lyDo == null,
                    LyDoKhongChon = lyDo
                };
            })
            .ToList();

        return model;
    }

    // Chọn một đề xuất

    // Hai bệnh nhân cùng được đề xuất một khung: ai xác nhận trước được khung (UPDATE có điều kiện Trong → DaDat),
    // người sau nhận thông báo và quay lại trang để chọn khung còn lại.
    public async Task<KetQuaDoiLich> ChonDeXuatAsync(string? token, int maDeXuat)
    {
        if (!LaTokenHopLe(token))
        {
            return KetQuaDoiLich.Loi("Liên kết không hợp lệ hoặc đã được sử dụng.");
        }

        DateTime now = ClinicTime.NowVn();

        var lich = await _context.LichHens
            .AsNoTracking()
            .Where(l => l.TokenDoiLich == token)
            .Select(l => new { l.Id, l.TrangThai, l.MaBenhNhan, l.MoTaTinhTrang, l.GiaKham })
            .FirstOrDefaultAsync();
        if (lich == null)
        {
            return KetQuaDoiLich.Loi("Liên kết không hợp lệ hoặc đã được sử dụng.");
        }
        if (lich.TrangThai != ClinicBookingStatuses.LichChoDoiLich)
        {
            return KetQuaDoiLich.Loi("Lịch hẹn này không còn ở trạng thái chờ đổi lịch.");
        }

        var deXuat = await _context.DeXuatDoiLiches
            .AsNoTracking()
            .Where(d => d.Id == maDeXuat && d.MaLichHenCu == lich.Id)
            .Select(d => new { d.Id, d.TrangThai, d.HetHan, d.MaKhungGioMoi, d.MaBacSiDichVuMoi })
            .FirstOrDefaultAsync();
        if (deXuat == null)
        {
            return KetQuaDoiLich.Loi("Đề xuất không tồn tại.");
        }
        if (deXuat.TrangThai != ClinicBookingStatuses.DeXuatChoPhanHoi)
        {
            return KetQuaDoiLich.Loi("Đề xuất này không còn hiệu lực.");
        }
        if (deXuat.HetHan <= now)
        {
            return KetQuaDoiLich.Loi("Đề xuất đã hết hạn. Vui lòng liên hệ phòng khám.");
        }

        var khung = await _context.KhungGios
            .AsNoTracking()
            .Where(k => k.Id == deXuat.MaKhungGioMoi)
            .Select(k => new
            {
                k.Id,
                k.TrangThai,
                TrangThaiCa = k.MaCaNavigation.TrangThai,
                Ngay = k.MaCaNavigation.NgayLam,
                k.GioBatDau,
                k.GioKetThuc
            })
            .FirstOrDefaultAsync();
        if (khung == null)
        {
            return KetQuaDoiLich.Loi("Khung giờ không tồn tại.");
        }
        if (khung.TrangThaiCa != ClinicBookingStatuses.CaHoatDong)
        {
            return KetQuaDoiLich.Loi("Ca làm việc này hiện không nhận lịch.");
        }
        if (khung.TrangThai != ClinicBookingStatuses.KhungGioTrong)
        {
            return KetQuaDoiLich.Loi("Khung giờ này vừa có người khác chọn. Vui lòng chọn khung giờ còn lại.");
        }
        if (khung.Ngay.ToDateTime(khung.GioBatDau) <= now)
        {
            return KetQuaDoiLich.Loi("Khung giờ này đã qua. Vui lòng chọn khung giờ khác.");
        }

        var thongTin = await _context.BacSiDichVus
            .AsNoTracking()
            .Where(x => x.Id == deXuat.MaBacSiDichVuMoi
                        && x.TrangThai
                        && x.MaBacSiNavigation.TrangThai
                        && x.MaBacSiNavigation.MaTaiKhoanNavigation.TrangThai
                        && x.MaDichVuNavigation.TrangThai)
            .Select(x => new
            {
                x.Id,
                TenDichVu = x.MaDichVuNavigation.TenDichVu,
                TenBacSi = x.MaBacSiNavigation.HoTen,
                HocVi = x.MaBacSiNavigation.HocVi
            })
            .FirstOrDefaultAsync();
        if (thongTin == null)
        {
            return KetQuaDoiLich.Loi("Bác sĩ hoặc dịch vụ này hiện không nhận lịch. Vui lòng liên hệ phòng khám.");
        }

        int maLichMoi;
        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            // 1. Nhận lịch cũ: chỉ khi còn ChoDoiLich và đúng token (chặn bấm hai lần / hai tab).
            int daNhanLich = await _context.LichHens
                .Where(l => l.Id == lich.Id && l.TrangThai == ClinicBookingStatuses.LichChoDoiLich && l.TokenDoiLich == token)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(l => l.TrangThai, ClinicBookingStatuses.LichDaHuy)
                    .SetProperty(l => l.NguoiHuy, (string?)NguoiHuyBenhNhan)
                    .SetProperty(l => l.LyDoHuy, (string?)"Đổi lịch do bác sĩ bận")
                    .SetProperty(l => l.TokenDoiLich, (string?)null));
            if (daNhanLich == 0)
            {
                await tx.RollbackAsync();
                return KetQuaDoiLich.Loi("Lịch hẹn này đã được xử lý trước đó.");
            }

            // 2. Nhận khung mới: UPDATE có điều kiện, 0 dòng nghĩa là người khác đã chọn trước.
            int daNhanKhung = await _context.KhungGios
                .Where(k => k.Id == khung.Id && k.TrangThai == ClinicBookingStatuses.KhungGioTrong)
                .ExecuteUpdateAsync(s => s.SetProperty(k => k.TrangThai, ClinicBookingStatuses.KhungGioDaDat));
            if (daNhanKhung == 0)
            {
                await tx.RollbackAsync();
                return KetQuaDoiLich.Loi("Khung giờ này vừa có người khác chọn. Vui lòng chọn khung giờ còn lại.");
            }

            // 3. Lịch mới (cùng bệnh nhân, mô tả và giá như lịch cũ).
            var moi = new LichHen
            {
                MaBenhNhan = lich.MaBenhNhan,
                MaBacSiDichVu = thongTin.Id,
                MaKhungGio = khung.Id,
                MoTaTinhTrang = lich.MoTaTinhTrang,
                GiaKham = lich.GiaKham,
                TrangThai = ClinicBookingStatuses.LichDaXacNhan,
                NgayTao = now
            };
            _context.LichHens.Add(moi);
            await _context.SaveChangesAsync();
            maLichMoi = moi.Id;

            // 4. Nối lịch cũ với lịch mới. Khung của lịch cũ giữ nguyên Khoa vì bác sĩ vẫn bận.
            await _context.LichHens
                .Where(l => l.Id == lich.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.MaLichHenMoi, (int?)maLichMoi));

            // 5. Đề xuất đã chọn → DaChuyenLich; các đề xuất còn lại của lịch này → DaDong.
            await _context.DeXuatDoiLiches
                .Where(d => d.Id == deXuat.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.TrangThai, ClinicBookingStatuses.DeXuatDaChuyenLich));
            await _context.DeXuatDoiLiches
                .Where(d => d.MaLichHenCu == lich.Id && d.Id != deXuat.Id && d.TrangThai == ClinicBookingStatuses.DeXuatChoPhanHoi)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.TrangThai, ClinicBookingStatuses.DeXuatDaDong));

            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            _context.ChangeTracker.Clear();
            return KetQuaDoiLich.Loi("Khung giờ này vừa có người khác chọn. Vui lòng chọn khung giờ còn lại.");
        }

        return new KetQuaDoiLich
        {
            ThanhCong = true,
            Message = "Đã đổi lịch khám thành công.",
            MaLichHenMoi = maLichMoi,
            TenBacSi = string.IsNullOrWhiteSpace(thongTin.HocVi) ? thongTin.TenBacSi : $"{thongTin.HocVi} {thongTin.TenBacSi}",
            TenDichVu = thongTin.TenDichVu,
            Ngay = khung.Ngay,
            GioBatDau = khung.GioBatDau,
            GioKetThuc = khung.GioKetThuc
        };
    }

    // Không phù hợp: hủy lịch

    public async Task<KetQuaDoiLich> HuyLichAsync(string? token)
    {
        if (!LaTokenHopLe(token))
        {
            return KetQuaDoiLich.Loi("Liên kết không hợp lệ hoặc đã được sử dụng.");
        }

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            int maLich = await _context.LichHens
                .Where(l => l.TokenDoiLich == token && l.TrangThai == ClinicBookingStatuses.LichChoDoiLich)
                .Select(l => l.Id)
                .FirstOrDefaultAsync();
            if (maLich == 0)
            {
                await tx.RollbackAsync();
                return KetQuaDoiLich.Loi("Lịch hẹn này đã được xử lý trước đó.");
            }

            int daHuy = await _context.LichHens
                .Where(l => l.Id == maLich && l.TrangThai == ClinicBookingStatuses.LichChoDoiLich && l.TokenDoiLich == token)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(l => l.TrangThai, ClinicBookingStatuses.LichDaHuy)
                    .SetProperty(l => l.NguoiHuy, (string?)NguoiHuyBenhNhan)
                    .SetProperty(l => l.LyDoHuy, (string?)"Hủy lịch sau khi bác sĩ báo bận")
                    .SetProperty(l => l.TokenDoiLich, (string?)null));
            if (daHuy == 0)
            {
                await tx.RollbackAsync();
                return KetQuaDoiLich.Loi("Lịch hẹn này đã được xử lý trước đó.");
            }

            await _context.DeXuatDoiLiches
                .Where(d => d.MaLichHenCu == maLich && d.TrangThai == ClinicBookingStatuses.DeXuatChoPhanHoi)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.TrangThai, ClinicBookingStatuses.DeXuatTuChoi));

            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            return KetQuaDoiLich.Loi("Không thể hủy lịch lúc này. Vui lòng thử lại.");
        }

        return new KetQuaDoiLich { ThanhCong = true, DaHuyLich = true, Message = "Đã hủy lịch khám." };
    }

    // Hết hạn đề xuất

    // Bệnh nhân không phản hồi trước HetHan thì mặc định là bệnh nhân hủy lịch:
    // đề xuất → HetHan, lịch ChoDoiLich → DaHuy (NguoiHuy = BenhNhan). Khung giờ cũ giữ nguyên Khoa vì bác sĩ vẫn bận.
    // Lịch không có đề xuất nào (lúc duyệt hết khung trống) không bị đụng, để admin tự sắp xếp.
    public async Task<int> XuLyHetHanAsync()
    {
        DateTime now = ClinicTime.NowVn();

        List<int> lichIds = await _context.DeXuatDoiLiches
            .AsNoTracking()
            .Where(d => d.TrangThai == ClinicBookingStatuses.DeXuatChoPhanHoi && d.HetHan <= now)
            .Select(d => d.MaLichHenCu)
            .Distinct()
            .ToListAsync();
        if (lichIds.Count == 0)
        {
            return 0;
        }

        await using var tx = await _context.Database.BeginTransactionAsync();

        // UPDATE có điều kiện: nếu bệnh nhân vừa chọn xong (lịch không còn ChoDoiLich) thì job không đụng tới.
        // Chỉ hủy khi lịch không còn đề xuất nào còn hạn.
        int soLichHuy = await _context.LichHens
            .Where(l => lichIds.Contains(l.Id)
                        && l.TrangThai == ClinicBookingStatuses.LichChoDoiLich
                        && !_context.DeXuatDoiLiches.Any(d => d.MaLichHenCu == l.Id
                                                              && d.TrangThai == ClinicBookingStatuses.DeXuatChoPhanHoi
                                                              && d.HetHan > now))
            .ExecuteUpdateAsync(s => s
                .SetProperty(l => l.TrangThai, ClinicBookingStatuses.LichDaHuy)
                .SetProperty(l => l.NguoiHuy, (string?)NguoiHuyBenhNhan)
                .SetProperty(l => l.LyDoHuy, (string?)LyDoHuyHetHan));

        await _context.DeXuatDoiLiches
            .Where(d => lichIds.Contains(d.MaLichHenCu)
                        && d.TrangThai == ClinicBookingStatuses.DeXuatChoPhanHoi
                        && d.HetHan <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.TrangThai, ClinicBookingStatuses.DeXuatHetHan));

        await tx.CommitAsync();
        return soLichHuy;
    }
}
