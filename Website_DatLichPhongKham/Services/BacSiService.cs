using Microsoft.EntityFrameworkCore;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Services;

public class BacSiService
{
    // Trạng thái bác sĩ được xem trên trang này (ChoDoiLich / DaHuy không hiển thị).
    private static readonly string[] TrangThaiHienThi =
    {
        ClinicBookingStatuses.LichDaXacNhan,
        ClinicBookingStatuses.LichDaCheckIn,
        ClinicBookingStatuses.LichDaKham
    };

    private const int SoDonHienThi = 10;
    private const int DoDaiLyDoToiDa = 255;

    private readonly QlDatLichPhongKhamContext _context;

    public BacSiService(QlDatLichPhongKhamContext context)
    {
        _context = context;
    }

    public async Task<BacSiViewModel> LayTrangAsync(int maTaiKhoan, string? ngay, string? trangThai, string? q, int trang)
    {
        DateTime now = ClinicTime.NowVn();
        DateOnly homNay = DateOnly.FromDateTime(now);

        var bacSi = await _context.BacSis
            .AsNoTracking()
            .Where(b => b.MaTaiKhoan == maTaiKhoan)
            .Select(b => new { b.Id, b.HoTen, b.HocVi })
            .FirstOrDefaultAsync();

        if (bacSi == null)
        {
            return new BacSiViewModel { CoHoSo = false, HomNay = homNay };
        }

        int maBacSi = bacSi.Id;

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
        string? locTrangThai = TrangThaiHienThi.Contains(trangThai ?? string.Empty) ? trangThai : null;
        if (trang < 1)
        {
            trang = 1;
        }

        // Truy vấn gốc: chỉ lịch của bác sĩ này, chỉ 3 trạng thái hiển thị.
        IQueryable<LichHen> cuaBacSi = _context.LichHens
            .AsNoTracking()
            .Where(l => l.MaBacSiDichVuNavigation.MaBacSi == maBacSi
                        && TrangThaiHienThi.Contains(l.TrangThai));

        // Thống kê
        var theoTrangThai = await cuaBacSi
            .GroupBy(l => l.TrangThai)
            .Select(g => new { TrangThai = g.Key, So = g.Count() })
            .ToListAsync();
        int Dem(string tt) => theoTrangThai.Where(x => x.TrangThai == tt).Sum(x => x.So);
        int soHomNay = await cuaBacSi.CountAsync(l => l.MaKhungGioNavigation.MaCaNavigation.NgayLam == homNay);

        // Danh sách (lọc thêm trên truy vấn gốc)
        IQueryable<LichHen> ds = cuaBacSi;
        if (ngayLoc.HasValue)
        {
            DateOnly n = ngayLoc.Value;
            ds = ds.Where(l => l.MaKhungGioNavigation.MaCaNavigation.NgayLam == n);
        }

        if (locTrangThai != null)
        {
            ds = ds.Where(l => l.TrangThai == locTrangThai);
        }

        if (tuKhoa != null)
        {
            ds = ds.Where(l => l.MaBenhNhanNavigation.HoTen.Contains(tuKhoa));
        }

        ds = locTatCaNgay
            ? ds.OrderByDescending(l => l.MaKhungGioNavigation.MaCaNavigation.NgayLam)
                .ThenBy(l => l.MaKhungGioNavigation.GioBatDau)
            : ds.OrderBy(l => l.MaKhungGioNavigation.GioBatDau)
                .ThenBy(l => l.Id);

        int tongBanGhi = await ds.CountAsync();
        int kichThuoc = BacSiViewModel.KichThuocTrangMacDinh;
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
                NgayKham = l.MaKhungGioNavigation.MaCaNavigation.NgayLam,
                l.MaKhungGioNavigation.GioBatDau,
                l.MaKhungGioNavigation.GioKetThuc,
                TenBenhNhan = l.MaBenhNhanNavigation.HoTen,
                NgaySinh = l.MaBenhNhanNavigation.NgaySinh,
                GioiTinh = l.MaBenhNhanNavigation.GioiTinh,
                SoDienThoai = l.MaBenhNhanNavigation.MaTaiKhoanNavigation.SoDienThoai,
                TenDichVu = l.MaBacSiDichVuNavigation.MaDichVuNavigation.TenDichVu,
                l.MoTaTinhTrang,
                l.TrangThai
            })
            .ToListAsync();

        List<BacSiLichHenRow> rows = rowsDb.Select(r =>
        {
            (string nhan, string loai) = PhanLoai(r.TrangThai);
            return new BacSiLichHenRow
            {
                MaLichHen = r.Id,
                NgayKham = r.NgayKham,
                GioBatDau = r.GioBatDau,
                GioKetThuc = r.GioKetThuc,
                TenBenhNhan = r.TenBenhNhan,
                Tuoi = TinhTuoi(r.NgaySinh, homNay),
                GioiTinh = r.GioiTinh,
                SoDienThoai = r.SoDienThoai,
                TenDichVu = r.TenDichVu,
                MoTaTinhTrang = r.MoTaTinhTrang,
                TrangThaiDb = r.TrangThai,
                NhanTrangThai = nhan,
                LoaiTrangThai = loai
            };
        }).ToList();

        return new BacSiViewModel
        {
            CoHoSo = true,
            TenBacSi = bacSi.HoTen,
            HocVi = bacSi.HocVi,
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
            SoTong = theoTrangThai.Sum(x => x.So),
            SoHomNay = soHomNay,
            SoDaXacNhan = Dem(ClinicBookingStatuses.LichDaXacNhan),
            SoDaCheckIn = Dem(ClinicBookingStatuses.LichDaCheckIn),
            SoDaKham = Dem(ClinicBookingStatuses.LichDaKham),
            Rows = rows
        };
    }

    public async Task<KetQuaCapNhatDaKham> CapNhatDaKhamAsync(int maTaiKhoan, int maLichHen)
    {
        int? maBacSi = await _context.BacSis
            .AsNoTracking()
            .Where(b => b.MaTaiKhoan == maTaiKhoan)
            .Select(b => (int?)b.Id)
            .FirstOrDefaultAsync();

        if (maBacSi == null)
        {
            return new KetQuaCapNhatDaKham { Message = "Tài khoản chưa có hồ sơ bác sĩ." };
        }

        int soDong = await _context.LichHens
            .Where(l => l.Id == maLichHen
                        && l.MaBacSiDichVuNavigation.MaBacSi == maBacSi
                        && l.TrangThai == ClinicBookingStatuses.LichDaCheckIn)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.TrangThai, ClinicBookingStatuses.LichDaKham));

        if (soDong > 0)
        {
            return new KetQuaCapNhatDaKham { ThanhCong = true, Message = "Đã cập nhật lịch hẹn #" + maLichHen + " là đã khám." };
        }

        // Không cập nhật được: tìm lý do. Chỉ tra trong lịch của bác sĩ này,
        // lịch của bác sĩ khác được báo như "không tìm thấy" để không lộ thông tin.
        string? trangThaiHienTai = await _context.LichHens
            .AsNoTracking()
            .Where(l => l.Id == maLichHen && l.MaBacSiDichVuNavigation.MaBacSi == maBacSi)
            .Select(l => l.TrangThai)
            .FirstOrDefaultAsync();

        string message = trangThaiHienTai switch
        {
            null => "Không tìm thấy lịch hẹn.",
            ClinicBookingStatuses.LichDaKham => "Lịch hẹn đã được cập nhật là đã khám trước đó.",
            ClinicBookingStatuses.LichDaXacNhan => "Lịch hẹn chưa check-in, không thể cập nhật là đã khám.",
            ClinicBookingStatuses.LichDaHuy => "Lịch hẹn đã bị hủy.",
            ClinicBookingStatuses.LichChoDoiLich => "Lịch hẹn đang chờ đổi lịch.",
            _ => "Trạng thái lịch hẹn không hợp lệ để cập nhật là đã khám."
        };

        return new KetQuaCapNhatDaKham { Message = message };
    }

    public async Task<BacSiQuanLyCaLamViecViewModel> LayCaLamViecAsync(int maTaiKhoan, DateOnly? ngayChon)
    {
        DateOnly homNay = ClinicTime.TodayVn();
        DateOnly ngay = ngayChon ?? homNay;
        var bacSi = await _context.BacSis.AsNoTracking()
            .Where(b => b.MaTaiKhoan == maTaiKhoan)
            .Select(b => new { b.Id, b.HoTen, b.HocVi })
            .FirstOrDefaultAsync();
        if (bacSi == null)
            return new BacSiQuanLyCaLamViecViewModel { HomNay = homNay, Ngay = ngay };

        DateOnly tuanDau = ngay.AddDays(-(((int)ngay.DayOfWeek + 6) % 7));
        DateOnly tuanCuoi = tuanDau.AddDays(7);
        var caDb = await _context.CaLamViecs.AsNoTracking()
            .Where(c => c.MaBacSi == bacSi.Id && c.NgayLam >= tuanDau && c.NgayLam < tuanCuoi)
            .OrderBy(c => c.NgayLam).ThenBy(c => c.GioBatDau)
            .Select(c => new
            {
                c.Id,
                c.NgayLam,
                c.LoaiCa,
                c.GioBatDau,
                c.GioKetThuc,
                KhungGios = c.KhungGios.OrderBy(k => k.GioBatDau).Select(k => new
                {
                    k.Id,
                    k.GioBatDau,
                    k.GioKetThuc,
                    k.TrangThai,
                    MaBenhNhan = k.LichHen != null && k.LichHen.TrangThai != ClinicBookingStatuses.LichDaHuy ? (int?)k.LichHen.MaBenhNhan : null,
                    TenBenhNhan = k.LichHen != null && k.LichHen.TrangThai != ClinicBookingStatuses.LichDaHuy ? k.LichHen.MaBenhNhanNavigation.HoTen : null,
                    TrangThaiLichHen = k.LichHen != null && k.LichHen.TrangThai != ClinicBookingStatuses.LichDaHuy ? k.LichHen.TrangThai : null
                }).ToList()
            }).ToListAsync();

        var donDb = await _context.DonBaoBans.AsNoTracking()
            .Where(d => d.MaBacSi == bacSi.Id)
            .OrderByDescending(d => d.NgayTao).ThenByDescending(d => d.Id)
            .Take(SoDonHienThi)
            .Select(d => new
            {
                d.Id,
                d.NgayBan,
                d.GioBatDau,
                d.GioKetThuc,
                d.LyDo,
                d.TrangThai,
                d.NgayTao,
                d.LyDoTuChoi,
                d.SoKhungKhoa,
                d.SoLichDoiLich
            })
            .ToListAsync();

        var ngayTrongTuan = Enumerable.Range(0, 7).Select(i => tuanDau.AddDays(i)).ToList();
        return new BacSiQuanLyCaLamViecViewModel
        {
            CoHoSo = true,
            TenBacSi = bacSi.HoTen,
            HocVi = bacSi.HocVi,
            HomNay = homNay,
            Ngay = ngay,
            CacNgay = ngayTrongTuan.Select(d => new BacSiCaLamViecNgay
            {
                Ngay = d,
                Thu = d.ToString("ddd", new System.Globalization.CultureInfo("vi-VN")),
                SoCa = caDb.Count(c => c.NgayLam == d),
                DuocChon = d == ngay
            }).ToList(),
            DonBaoBans = donDb.Select(d =>
            {
                (string nhan, string loai) = DonBaoBanHienThi.PhanLoai(d.TrangThai);
                return new BacSiDonBaoBanItem
                {
                    Id = d.Id,
                    Ngay = d.NgayBan,
                    GioBatDau = d.GioBatDau,
                    GioKetThuc = d.GioKetThuc,
                    LyDo = d.LyDo,
                    TrangThai = d.TrangThai,
                    NhanTrangThai = nhan,
                    LoaiTrangThai = loai,
                    NgayTao = d.NgayTao,
                    LyDoTuChoi = d.LyDoTuChoi,
                    SoKhungKhoa = d.SoKhungKhoa,
                    SoLichDoiLich = d.SoLichDoiLich
                };
            }).ToList(),
            CaTrongNgay = caDb.Where(c => c.NgayLam == ngay).Select(c => new BacSiCaLamViecItem
            {
                MaCa = c.Id,
                LoaiCa = c.LoaiCa,
                GioBatDau = c.GioBatDau,
                GioKetThuc = c.GioKetThuc,
                KhungGios = c.KhungGios.Select(k => new BacSiKhungGioItem
                {
                    Id = k.Id,
                    GioBatDau = k.GioBatDau,
                    GioKetThuc = k.GioKetThuc,
                    TrangThai = k.TrangThai,
                    MaBenhNhan = k.MaBenhNhan,
                    TenBenhNhan = k.TenBenhNhan,
                    TrangThaiLichHen = k.TrangThaiLichHen
                }).ToList()
            }).ToList()
        };
    }

    // Nhãn hiển thị theo trạng thái DB (không suy diễn thêm "Đã qua").
    private static (string Nhan, string Loai) PhanLoai(string trangThaiDb) => trangThaiDb switch
    {
        ClinicBookingStatuses.LichDaXacNhan => ("Đã xác nhận", LichHenHienThi.LoaiOk),
        ClinicBookingStatuses.LichDaCheckIn => ("Đã check-in", LichHenHienThi.LoaiCheckIn),
        ClinicBookingStatuses.LichDaKham => ("Đã khám", LichHenHienThi.LoaiDaKham),
        _ => (trangThaiDb, LichHenHienThi.LoaiCho)
    };

    private static int TinhTuoi(DateOnly ngaySinh, DateOnly homNay)
    {
        int tuoi = homNay.Year - ngaySinh.Year;
        if (homNay < ngaySinh.AddYears(tuoi))
        {
            tuoi--;
        }

        return Math.Max(0, tuoi);
    }

    //Đơn báo bận đột xuất
    // Bác sĩ chỉ gửi đơn. Khóa khung, đổi lịch và gửi email chỉ xảy ra khi quản trị viên duyệt (QuanTriService).

    public async Task<BacSiKetQuaDonBaoBan> TaoDonBaoBanAsync(int maTaiKhoan, BacSiTaoDonBaoBanInput input)
    {
        DateTime now = ClinicTime.NowVn();
        DateOnly homNay = DateOnly.FromDateTime(now);
        TimeOnly gioHienTai = TimeOnly.FromDateTime(now);

        if (input.Ngay is not DateOnly ngay || input.GioBatDau is not TimeOnly gioA || input.GioKetThuc is not TimeOnly gioB)
        {
            return new BacSiKetQuaDonBaoBan { Message = "Vui lòng nhập đầy đủ ngày và khoảng giờ báo bận." };
        }

        string? lyDo = input.LyDo?.Trim();
        if (string.IsNullOrEmpty(lyDo))
        {
            return new BacSiKetQuaDonBaoBan { Message = "Vui lòng nhập lý do báo bận." };
        }
        if (lyDo.Length > DoDaiLyDoToiDa)
        {
            return new BacSiKetQuaDonBaoBan { Message = $"Lý do tối đa {DoDaiLyDoToiDa} ký tự." };
        }
        if (ngay < homNay)
        {
            return new BacSiKetQuaDonBaoBan { Message = "Không thể báo bận cho ngày đã qua." };
        }
        if (gioB <= gioA)
        {
            return new BacSiKetQuaDonBaoBan { Message = "Giờ kết thúc phải sau giờ bắt đầu." };
        }

        int? maBacSi = await _context.BacSis
            .AsNoTracking()
            .Where(b => b.MaTaiKhoan == maTaiKhoan)
            .Select(b => (int?)b.Id)
            .FirstOrDefaultAsync();
        if (maBacSi == null)
        {
            return new BacSiKetQuaDonBaoBan { Message = "Tài khoản chưa có hồ sơ bác sĩ." };
        }

        // Khoảng giờ phải trùm ít nhất một khung chưa kết thúc của ca đang hoạt động.
        bool laHomNay = ngay == homNay;
        bool coKhung = await _context.KhungGios
            .AsNoTracking()
            .AnyAsync(k => k.MaCaNavigation.MaBacSi == maBacSi
                           && k.MaCaNavigation.NgayLam == ngay
                           && k.MaCaNavigation.TrangThai == ClinicBookingStatuses.CaHoatDong
                           && k.GioBatDau >= gioA && k.GioKetThuc <= gioB
                           && (!laHomNay || k.GioKetThuc > gioHienTai));
        if (!coKhung)
        {
            return new BacSiKetQuaDonBaoBan { Message = "Không có khung giờ nào nằm trọn trong khoảng đã chọn (hoặc đã qua giờ)." };
        }

        bool trungDon = await _context.DonBaoBans
            .AsNoTracking()
            .AnyAsync(d => d.MaBacSi == maBacSi
                           && d.NgayBan == ngay
                           && d.TrangThai == ClinicBookingStatuses.DonChoDuyet
                           && d.GioBatDau < gioB && d.GioKetThuc > gioA);
        if (trungDon)
        {
            return new BacSiKetQuaDonBaoBan { Message = "Đã có đơn báo bận đang chờ duyệt trùng khoảng giờ này." };
        }

        _context.DonBaoBans.Add(new DonBaoBan
        {
            MaBacSi = maBacSi.Value,
            NgayBan = ngay,
            GioBatDau = gioA,
            GioKetThuc = gioB,
            LyDo = lyDo,
            TrangThai = ClinicBookingStatuses.DonChoDuyet,
            NgayTao = now
        });
        await _context.SaveChangesAsync();

        return new BacSiKetQuaDonBaoBan
        {
            ThanhCong = true,
            Message = "Đã gửi đơn báo bận cho quản trị viên. Khung giờ chỉ bị khóa sau khi đơn được duyệt."
        };
    }

    public async Task<BacSiKetQuaDonBaoBan> HuyDonBaoBanAsync(int maTaiKhoan, int maDon)
    {
        int? maBacSi = await _context.BacSis
            .AsNoTracking()
            .Where(b => b.MaTaiKhoan == maTaiKhoan)
            .Select(b => (int?)b.Id)
            .FirstOrDefaultAsync();
        if (maBacSi == null)
        {
            return new BacSiKetQuaDonBaoBan { Message = "Tài khoản chưa có hồ sơ bác sĩ." };
        }

        // Chỉ hủy được đơn của chính mình và còn chờ duyệt (UPDATE có điều kiện, tránh đua với bước duyệt).
        int soDong = await _context.DonBaoBans
            .Where(d => d.Id == maDon && d.MaBacSi == maBacSi && d.TrangThai == ClinicBookingStatuses.DonChoDuyet)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.TrangThai, ClinicBookingStatuses.DonDaHuy)
                .SetProperty(d => d.NgayXuLy, (DateTime?)ClinicTime.NowVn()));

        return soDong > 0
            ? new BacSiKetQuaDonBaoBan { ThanhCong = true, Message = "Đã hủy đơn báo bận #" + maDon + "." }
            : new BacSiKetQuaDonBaoBan { Message = "Không thể hủy: đơn không tồn tại hoặc đã được quản trị viên xử lý." };
    }
}
