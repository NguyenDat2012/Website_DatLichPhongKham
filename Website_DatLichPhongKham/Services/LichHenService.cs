using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Globalization;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Services
{
    public class LichHenService
    {
        private const string AnhBacSiMacDinh = "/img/default_img_doctor.png";
        private const int SoNgayHienThi = 6;

        private readonly QlDatLichPhongKhamContext _context;
        private readonly ClinicInfoOptions _clinicInfo;

        public LichHenService(
            QlDatLichPhongKhamContext context,
            IOptions<ClinicInfoOptions> clinicInfo)
        {
            _context = context;
            _clinicInfo = clinicInfo.Value;
        }

        public async Task<DatLichPageViewModel> BuildDatLichPageAsync(
            int? maDichVu, int? maBacSi, string? tuanBatDau, string? ngay)
        {
            if (!maDichVu.HasValue || maDichVu.Value <= 0)
            {
                return new DatLichPageViewModel
                {
                    ErrorMessage = "Vui lòng chọn dịch vụ trước khi đặt lịch khám."
                };
            }

            // Danh sách bác sĩ làm dịch vụ này (dùng cho cửa sổ "Thay đổi")
            List<BacSiDichVu> doctors = await BacSiDichVuHoatDong()
                .Include(x => x.MaBacSiNavigation)
                .Include(x => x.MaDichVuNavigation)
                .Where(x => x.MaDichVu == maDichVu.Value)
                .OrderBy(x => x.MaBacSiNavigation.HoTen)
                .ToListAsync();

            // Bác sĩ đang chọn: theo maBacSi, nếu không có thì lấy bác sĩ có mã nhỏ nhất
            BacSiDichVu? link = maBacSi.HasValue && maBacSi.Value > 0
                ? doctors.FirstOrDefault(x => x.MaBacSi == maBacSi.Value)
                : doctors.OrderBy(x => x.MaBacSi).FirstOrDefault();

            if (link == null)
            {
                return new DatLichPageViewModel
                {
                    ErrorMessage = "Dịch vụ không tồn tại hoặc hiện chưa có bác sĩ phụ trách."
                };
            }

            // Tuần đang xem và ngày đang chọn (không cho chọn ngày đã qua)
            DateOnly today = ClinicTime.TodayVn();
            DateOnly weekStart = ParseDate(tuanBatDau) ?? ParseDate(ngay) ?? today;
            if (weekStart < today)
            {
                weekStart = today;
            }

            DateOnly selectedDate = ParseDate(ngay) ?? weekStart;
            if (selectedDate < weekStart || selectedDate >= weekStart.AddDays(SoNgayHienThi))
            {
                selectedDate = weekStart;
            }

            // Các ngày trong tuần
            List<NgayKhamItem> days = new();
            for (int i = 0; i < SoNgayHienThi; i++)
            {
                DateOnly d = weekStart.AddDays(i);
                days.Add(new NgayKhamItem
                {
                    Date = FormatDate(d),
                    WeekdayLabel = WeekdayLabel(d, d == today),
                    DayNumber = d.Day,
                    Selected = d == selectedDate
                });
            }

            // Khung giờ của bác sĩ trong ngày đang chọn
            List<KhungGio> khungGios = await _context.KhungGios
                .Include(k => k.MaCaNavigation)
                .Where(k => k.MaCaNavigation.MaBacSi == link.MaBacSi
                         && k.MaCaNavigation.NgayLam == selectedDate
                         && k.MaCaNavigation.TrangThai == ClinicBookingStatuses.CaHoatDong)
                .OrderBy(k => k.GioBatDau)
                .ToListAsync();

            List<KhungGioItem> morning = new();
            List<KhungGioItem> afternoon = new();
            bool laHomNay = selectedDate == today;
            TimeOnly gioHienTai = TimeOnly.FromDateTime(ClinicTime.NowVn());

            foreach (KhungGio k in khungGios)
            {
                KhungGioItem item = new()
                {
                    Id = k.Id,
                    Label = k.GioBatDau.ToString("HH:mm"),
                    // Chỉ khung giờ "Trong" mới cho đặt (DaDat = đã có lịch, Khoa = bác sĩ nghỉ/bận)
                    Available = k.TrangThai == ClinicBookingStatuses.KhungGioTrong
                                && (!laHomNay || k.GioBatDau > gioHienTai)
                };

                bool laCaChieu = k.MaCaNavigation.LoaiCa == ClinicBookingStatuses.CaChieu
                                 || k.GioBatDau >= new TimeOnly(12, 0);
                if (laCaChieu)
                {
                    afternoon.Add(item);
                }
                else
                {
                    morning.Add(item);
                }
            }

            // Gói dữ liệu gửi sang view
            BacSi bacSi = link.MaBacSiNavigation;
            DateOnly tuanTruoc = weekStart.AddDays(-SoNgayHienThi);
            if (tuanTruoc < today)
            {
                tuanTruoc = today;
            }

            return new DatLichPageViewModel
            {
                MaDichVu = link.MaDichVu,
                MaBacSi = link.MaBacSi,
                TenDichVu = link.MaDichVuNavigation.TenDichVu,
                GiaKham = link.MaDichVuNavigation.GiaKham,
                TenBacSi = bacSi.HoTen,
                HocVi = bacSi.HocVi,
                AnhBacSi = string.IsNullOrWhiteSpace(bacSi.AnhDaiDien) ? AnhBacSiMacDinh : bacSi.AnhDaiDien,
                DiaDiem = _clinicInfo.Address,
                DanhSachBacSi = doctors,

                SelectedDate = FormatDate(selectedDate),
                TuanBatDau = FormatDate(weekStart),
                TuanTruoc = FormatDate(tuanTruoc),
                TuanSau = FormatDate(weekStart.AddDays(SoNgayHienThi)),
                CoTheLuiTuan = weekStart > today,
                MonthLabel = $"Tháng {weekStart.Month}, {weekStart.Year}",
                Days = days,
                MorningSlots = morning,
                AfternoonSlots = afternoon
            };
        }

        // Đặt thành công: (null, Id lịch hẹn vừa lưu). Có lỗi: (nội dung lỗi để hiển thị, 0)
        public async Task<(string? Error, int LichHenId)> DatLichAsync(int accountId, DatLichRequest request)
        {
            if (request.MaKhungGio <= 0)
            {
                return ("Vui lòng chọn khung giờ khám.", 0);
            }

            BenhNhan? benhNhan = await _context.BenhNhans
                .FirstOrDefaultAsync(b => b.MaTaiKhoan == accountId);
            if (benhNhan == null)
            {
                return ("Tài khoản chưa có hồ sơ bệnh nhân. Vui lòng liên hệ phòng khám.", 0);
            }

            // Bác sĩ có làm dịch vụ này không
            BacSiDichVu? result = await BacSiDichVuHoatDong()
                .Include(x => x.MaDichVuNavigation)
                .FirstOrDefaultAsync(x => x.MaDichVu == request.MaDichVu && x.MaBacSi == request.MaBacSi);
            if (result == null)
            {
                return ("Bác sĩ không thể thực hiện dịch vụ đã chọn.", 0);
            }

            // Khung giờ có đặt được không
            KhungGio? slot = await _context.KhungGios
                .Include(k => k.MaCaNavigation)
                .FirstOrDefaultAsync(k => k.Id == request.MaKhungGio);
            if (slot == null)
            {
                return ("Khung giờ không tồn tại.", 0);
            }

            string? error = KiemTraSlot(slot, result.MaBacSi);
            if (error != null)
            {
                return (error, 0);
            }

            // Tạo lịch hẹn và đổi khung giờ sang "DaDat" (SaveChanges lưu cả hai trong 1 giao dịch)
            LichHen lichHen = new()
            {
                MaBenhNhan = benhNhan.Id,
                MaBacSiDichVu = result.Id,
                MaKhungGio = slot.Id,
                MoTaTinhTrang = string.IsNullOrWhiteSpace(request.MoTaTinhTrang) ? null : request.MoTaTinhTrang.Trim(),
                GiaKham = result.MaDichVuNavigation.GiaKham,
                TrangThai = ClinicBookingStatuses.LichDaXacNhan,
                NgayTao = ClinicTime.NowVn()
            };
            _context.LichHens.Add(lichHen);
            slot.TrangThai = ClinicBookingStatuses.KhungGioDaDat;

            try
            {
                await _context.SaveChangesAsync();
                return (null, lichHen.Id);
            }
            catch (DbUpdateException)
            {
                // Hai người đặt cùng lúc: CSDL chặn người đến sau (UX_LichHen_KhungGio_Active)
                _context.ChangeTracker.Clear();
                return ("Khung giờ này vừa được đặt. Vui lòng chọn giờ khác.", 0);
            }
        }

        public async Task<DatLichThanhCongViewModel?> LayThongTinDatLichThanhCongAsync(int maLichHen, int accountId)
        {
            return await _context.LichHens
                .AsNoTracking()
                .Where(l => l.Id == maLichHen && l.MaBenhNhanNavigation.MaTaiKhoan == accountId)
                .Select(l => new DatLichThanhCongViewModel
                {
                    MaLichHen = l.Id,
                    SoDienThoai = l.MaBenhNhanNavigation.MaTaiKhoanNavigation.SoDienThoai
                })
                .FirstOrDefaultAsync();
        }

        // Bác sĩ đang hoạt động và dịch vụ đang hoạt động
        private IQueryable<BacSiDichVu> BacSiDichVuHoatDong()
        {
            return _context.BacSiDichVus.Where(x =>
                x.TrangThai
                && x.MaBacSiNavigation.TrangThai
                && x.MaBacSiNavigation.MaTaiKhoanNavigation.TrangThai
                && x.MaDichVuNavigation.TrangThai);
        }

        private static string? KiemTraSlot(KhungGio slot, int maBacSi)
        {
            CaLamViec ca = slot.MaCaNavigation;

            if (ca.MaBacSi != maBacSi)
            {
                return "Khung giờ không thuộc bác sĩ đang chọn.";
            }

            if (ca.TrangThai != ClinicBookingStatuses.CaHoatDong)
            {
                return "Ca làm việc này hiện không nhận lịch.";
            }

            if (slot.TrangThai == ClinicBookingStatuses.KhungGioDaDat)
            {
                return "Khung giờ này vừa được đặt. Vui lòng chọn giờ khác.";
            }

            if (slot.TrangThai != ClinicBookingStatuses.KhungGioTrong)
            {
                return "Khung giờ không còn khả dụng.";
            }

            DateTime now = ClinicTime.NowVn();
            if (ca.NgayLam < DateOnly.FromDateTime(now))
            {
                return "Không thể đặt lịch cho ngày trong quá khứ.";
            }

            if (ca.NgayLam == DateOnly.FromDateTime(now) && slot.GioBatDau <= TimeOnly.FromDateTime(now))
            {
                return "Khung giờ này đã qua. Vui lòng chọn giờ khác.";
            }

            return null;
        }

        private static DateOnly? ParseDate(string? value)
        {
            if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
            {
                return date;
            }

            return null;
        }

        private static string FormatDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static string WeekdayLabel(DateOnly date, bool isToday)
        {
            string label = date.DayOfWeek switch
            {
                DayOfWeek.Monday => "T2",
                DayOfWeek.Tuesday => "T3",
                DayOfWeek.Wednesday => "T4",
                DayOfWeek.Thursday => "T5",
                DayOfWeek.Friday => "T6",
                DayOfWeek.Saturday => "T7",
                _ => "CN"
            };

            return isToday ? $"{label} (Nay)" : label;
        }
    }
}