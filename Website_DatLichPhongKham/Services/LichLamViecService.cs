using Microsoft.EntityFrameworkCore;
using System.Globalization;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Services;

// Nghiệp vụ lịch làm việc bác sĩ cho trang quản trị.
// Controller chỉ gọi service; Razor View chỉ hiển thị.
public class LichLamViecService
{
    private readonly QlDatLichPhongKhamContext _context;

    public LichLamViecService(QlDatLichPhongKhamContext context)
    {
        _context = context;
    }

   
    public async Task<LichLamViecPageViewModel> LayLichAsync(DateOnly ngay, int? maBacSi, string? tuKhoa)
    {
        string? tuKhoaSach = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();

        //Bác sĩ đang hoạt động (dùng cho dropdown lọc, modal và các dòng lịch)
        List<BacSiOption> tatCaBacSi = await _context.BacSis
            .AsNoTracking()
            .Where(b => b.TrangThai && b.MaTaiKhoanNavigation.TrangThai)
            .OrderBy(b => b.HoTen)
            .Select(b => new BacSiOption
            {
                Id = b.Id,
                HoTen = b.HoTen,
                HocVi = b.HocVi,
                AnhDaiDien = b.AnhDaiDien
            })
            .ToListAsync();

        //Ca + khung giờ của đúng ngày đang xem
        List<CaLamViecItem> cas = await _context.CaLamViecs
            .AsNoTracking()
            .Where(c => c.NgayLam == ngay && (maBacSi == null || c.MaBacSi == maBacSi))
            .OrderBy(c => c.GioBatDau)
            .Select(c => new CaLamViecItem
            {
                Id = c.Id,
                MaBacSi = c.MaBacSi,
                LoaiCa = c.LoaiCa,
                GioBatDau = c.GioBatDau,
                GioKetThuc = c.GioKetThuc,
                TrangThai = c.TrangThai,
                KhungGios = c.KhungGios
                    .OrderBy(k => k.GioBatDau)
                    .Select(k => new KhungGioQuanTriItem
                    {
                        Id = k.Id,
                        GioBatDau = k.GioBatDau,
                        GioKetThuc = k.GioKetThuc,
                        TrangThaiDb = k.TrangThai
                    })
                    .ToList()
            })
            .ToListAsync();

        //Lịch hẹn còn hiệu lực của ngày đó (bỏ DaHuy). Truy vấn riêng để tránh Include
        //quan hệ 1-1 KhungGio.LichHen (các lịch đã hủy cùng khung giờ có thể tồn tại song song).
        var lichHens = await _context.LichHens
            .AsNoTracking()
            .Where(l => l.TrangThai != ClinicBookingStatuses.LichDaHuy
                        && l.MaKhungGioNavigation.MaCaNavigation.NgayLam == ngay
                        && (maBacSi == null || l.MaKhungGioNavigation.MaCaNavigation.MaBacSi == maBacSi))
            .Select(l => new
            {
                l.MaKhungGio,
                l.TrangThai,
                TenBenhNhan = l.MaBenhNhanNavigation.HoTen,
                TenDichVu = l.MaBacSiDichVuNavigation.MaDichVuNavigation.TenDichVu
            })
            .ToListAsync();

        Dictionary<int, (string TrangThai, string BenhNhan, string DichVu)> lichTheoKhung = lichHens
            .GroupBy(l => l.MaKhungGio)
            .ToDictionary(g => g.Key, g =>
            {
                var l = g.First();
                return (l.TrangThai, l.TenBenhNhan, l.TenDichVu);
            });

        var model = new LichLamViecPageViewModel
        {
            Ngay = ngay,
            HomNay = ClinicTime.TodayVn(),
            MaBacSi = maBacSi,
            TuKhoa = tuKhoaSach,
            DanhSachBacSi = tatCaBacSi
        };

        //Điền trạng thái hiển thị + đếm
        int phutMin = LichLamViecPageViewModel.ToPhut(new TimeOnly(8, 0));
        int phutMax = LichLamViecPageViewModel.ToPhut(new TimeOnly(18, 0));

        foreach (CaLamViecItem ca in cas)
        {
            foreach (KhungGioQuanTriItem k in ca.KhungGios)
            {
                

                if (lichTheoKhung.TryGetValue(k.Id, out var lich))
                {
                    k.TenBenhNhan = lich.BenhNhan;
                    k.TenDichVu = lich.DichVu;
                    k.TrangThaiLich = lich.TrangThai;
                }

                switch (k.TrangThaiDb)
                {
                    case ClinicBookingStatuses.KhungGioTrong: model.SoKhungTrong++; break;
                    case ClinicBookingStatuses.KhungGioDaDat: model.SoKhungDaDat++; break;
                    case ClinicBookingStatuses.KhungGioKhoa: model.SoKhungKhoa++; break;
                }
            }

            // Mở rộng trục giờ nếu có ca nằm ngoài 08:00 - 18:00
            phutMin = Math.Min(phutMin, LichLamViecPageViewModel.ToPhut(ca.GioBatDau) / 60 * 60);
            phutMax = Math.Max(phutMax, (LichLamViecPageViewModel.ToPhut(ca.GioKetThuc) + 59) / 60 * 60);
        }

        model.ViewBatDauPhut = phutMin;
        model.ViewKetThucPhut = Math.Min(phutMax, 24 * 60);

        // 5) Dòng bác sĩ hiển thị: lọc theo bác sĩ + từ khóa (tên, học vị, loại ca)
        ILookup<int, CaLamViecItem> casTheoBacSi = cas.ToLookup(c => c.MaBacSi);

        IEnumerable<BacSiOption> hienThi = tatCaBacSi;
        if (maBacSi.HasValue)
        {
            hienThi = hienThi.Where(b => b.Id == maBacSi.Value);
        }
        if (tuKhoaSach != null)
        {
            hienThi = hienThi.Where(b =>
                ChuaChuoi(b.HoTen, tuKhoaSach)
                || ChuaChuoi(b.HocVi, tuKhoaSach)
                || casTheoBacSi[b.Id].Any(c => ChuaChuoi(c.NhanLoaiCa, tuKhoaSach)));
        }

        model.Rows = hienThi
            .Select(b => new BacSiLichRow { BacSi = b, Cas = casTheoBacSi[b.Id].ToList() })
            .ToList();

        return model;
    }

    // Không phân biệt hoa/thường và dấu tiếng Việt
    private static bool ChuaChuoi(string nguon, string tim) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(
            nguon, tim, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    
    // Tạo ca + sinh khung giờ 30 phút trong CÙNG MỘT giao dịch
    public async Task<KetQuaTaoCa> TaoCaAsync(TaoCaViewModel m)
    {
        // Dữ liệu tĩnh đã được TaoCaViewModel.Validate kiểm tra; ở đây chỉ kiểm tra theo DB.
        DateOnly ngay = m.NgayLam!.Value;
        int batDau = TaoCaViewModel.ToPhut(m.GioBatDau!.Value);
        int ketThuc = TaoCaViewModel.ToPhut(m.GioKetThuc!.Value);
        string loaiCa = m.LoaiCa!;

        // Bác sĩ tồn tại và còn hoạt động (cả hồ sơ lẫn tài khoản)
        var bacSi = await _context.BacSis
            .AsNoTracking()
            .Where(b => b.Id == m.MaBacSi)
            .Select(b => new { b.HoTen, b.TrangThai, TaiKhoanHoatDong = b.MaTaiKhoanNavigation.TrangThai })
            .FirstOrDefaultAsync();

        if (bacSi == null)
        {
            return Loi("Bác sĩ không tồn tại.");
        }
        if (!bacSi.TrangThai || !bacSi.TaiKhoanHoatDong)
        {
            return Loi("Bác sĩ đang ngừng hoạt động, không thể phân lịch.");
        }

        // Trùng ca: cùng bác sĩ + ngày + loại ca (index UX_CaLamViec_BacSi_Ngay_Ca) hoặc giờ chồng nhau
        var caTrongNgay = await _context.CaLamViecs
            .AsNoTracking()
            .Where(c => c.MaBacSi == m.MaBacSi && c.NgayLam == ngay)
            .Select(c => new { c.LoaiCa, c.GioBatDau, c.GioKetThuc })
            .ToListAsync();

        if (caTrongNgay.Any(c => c.LoaiCa == loaiCa))
        {
            return Loi($"Bác sĩ đã có ca {TenLoaiCa(loaiCa)} ngày {ngay:dd/MM/yyyy}.");
        }

        foreach (var c in caTrongNgay)
        {
            int cBd = TaoCaViewModel.ToPhut(c.GioBatDau);
            int cKt = TaoCaViewModel.ToPhut(c.GioKetThuc);
            if (cBd < ketThuc && batDau < cKt)
            {
                return Loi($"Khoảng giờ bị trùng với ca {TenLoaiCa(c.LoaiCa)} ({c.GioBatDau:HH\\:mm} - {c.GioKetThuc:HH\\:mm}) đã có.");
            }
        }

        // Ca nghỉ -> khung Khoa; ca hoạt động -> khung Trong (đúng quy tắc của script SQL mẫu)
        string trangThaiKhung = m.TrangThai == ClinicBookingStatuses.CaNghi
            ? ClinicBookingStatuses.KhungGioKhoa
            : ClinicBookingStatuses.KhungGioTrong;

        CaLamViec ca = new()
        {
            MaBacSi = m.MaBacSi,
            NgayLam = ngay,
            LoaiCa = loaiCa,
            GioBatDau = new TimeOnly(batDau / 60, batDau % 60),
            GioKetThuc = new TimeOnly(ketThuc / 60, ketThuc % 60),
            TrangThai = m.TrangThai!
        };

        // Chỉ tạo khung nằm hoàn toàn trong ca; phần lẻ cuối ca (< 30 phút) bị bỏ
        int soKhung = 0;
        for (int p = batDau; p + TaoCaViewModel.ThoiLuongKhungPhut <= ketThuc; p += TaoCaViewModel.ThoiLuongKhungPhut)
        {
            int pKt = p + TaoCaViewModel.ThoiLuongKhungPhut;
            ca.KhungGios.Add(new KhungGio
            {
                GioBatDau = new TimeOnly(p / 60, p % 60),
                GioKetThuc = new TimeOnly(pKt / 60, pKt % 60),
                TrangThai = trangThaiKhung
            });
            soKhung++;
        }

        _context.CaLamViecs.Add(ca);

        try
        {
            // 1 lần SaveChanges = 1 giao dịch: hoặc có cả ca và khung giờ, hoặc không có gì
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Gửi lưu 2 lần / hai quản trị viên cùng lúc: index unique chặn bản thứ hai
            _context.ChangeTracker.Clear();
            return Loi("Ca làm việc này đã tồn tại hoặc vừa được tạo. Vui lòng tải lại trang.");
        }

        return new KetQuaTaoCa
        {
            ThanhCong = true,
            SoKhungGio = soKhung,
            Message = $"Đã tạo ca {TenLoaiCa(loaiCa)} cho {bacSi.HoTen} ngày {ngay:dd/MM/yyyy} với {soKhung} khung giờ."
        };
    }

    private static KetQuaTaoCa Loi(string message) => new() { ThanhCong = false, Message = message };

    private static string TenLoaiCa(string loaiCa) => loaiCa switch
    {
        ClinicBookingStatuses.CaSang => "sáng",
        ClinicBookingStatuses.CaChieu => "chiều",
        _ => loaiCa
    };
}
