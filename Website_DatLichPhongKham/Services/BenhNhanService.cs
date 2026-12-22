using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Globalization;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Services
{
    public enum KetQuaCapNhatHoSo { ThanhCong, KhongTimThayBenhNhan, XungDotDuLieu }

    public sealed record KetQuaDoiLichHen(bool ThanhCong, string? Loi, int? MaLichHenMoi, bool KhongTimThayLichHen = false);

    public class BenhNhanService
    {
        private readonly QlDatLichPhongKhamContext _context;
        private readonly ClinicInfoOptions _clinicInfo;

        public BenhNhanService(QlDatLichPhongKhamContext context, IOptions<ClinicInfoOptions> clinicInfo)
        {
            _context = context;
            _clinicInfo = clinicInfo.Value;
        }

        // Dựng dữ liệu cả trang. Dùng cho Index và cho CapNhatThongTin khi cần vẽ lại trang kèm lỗi.
        public async Task<BenhNhanIndexViewModel?> BuildPageIndexAsync(
            int accountId,
            int maBenhNhan,
            int? doiLich,
            int? maBacSiMoi,
            string? ngayDoi)
        {
            ThongTinBenhNhanViewModel? thongTin = await _context.BenhNhans
                .AsNoTracking()
                .Where(b => b.Id == maBenhNhan && b.MaTaiKhoan == accountId)
                .Select(b => new ThongTinBenhNhanViewModel
                {
                    MaBenhNhan = b.Id,
                    HoTen = b.HoTen,
                    NgaySinh = b.NgaySinh,
                    GioiTinh = b.GioiTinh,
                    DiaChi = b.DiaChi,
                    Email = b.MaTaiKhoanNavigation.Email,
                    SoDienThoai = b.MaTaiKhoanNavigation.SoDienThoai
                }).FirstOrDefaultAsync();

            if (thongTin == null)
            {
                return null;
            }

            // Chỉ lấy các cột cần dùng. Ngày + giờ nằm ở 2 bảng nên ghép và phân loại trong bộ nhớ.
            var rows = await _context.LichHens
                .AsNoTracking()
                .Where(l => l.MaBenhNhan == maBenhNhan)
                .Select(l => new
                {
                    l.Id,
                    TenDichVu = l.MaBacSiDichVuNavigation.MaDichVuNavigation.TenDichVu,
                    TenBacSi = l.MaBacSiDichVuNavigation.MaBacSiNavigation.HoTen,
                    HocVi = l.MaBacSiDichVuNavigation.MaBacSiNavigation.HocVi,
                    Ngay = l.MaKhungGioNavigation.MaCaNavigation.NgayLam,
                    l.MaKhungGioNavigation.GioBatDau,
                    l.MaKhungGioNavigation.GioKetThuc,
                    l.TrangThai,
                    l.GiaKham,
                    l.MoTaTinhTrang,
                    l.LyDoHuy
                }).ToListAsync();

            DateTime now = ClinicTime.NowVn();
            List<LichHenBenhNhanViewModel> sapToi = new();
            List<LichHenBenhNhanViewModel> lichSu = new();

            foreach (var r in rows)
            {
                DateTime batDau = r.Ngay.ToDateTime(r.GioBatDau);

                LichHenBenhNhanViewModel item = new()
                {
                    MaLichHen = r.Id,
                    TenDichVu = r.TenDichVu,
                    TenBacSi = r.TenBacSi,
                    HocVi = r.HocVi,
                    NgayKham = r.Ngay,
                    GioBatDau = r.GioBatDau,
                    GioKetThuc = r.GioKetThuc,
                    TrangThai = r.TrangThai,
                    GiaKham = r.GiaKham,
                    MoTaTinhTrang = r.MoTaTinhTrang,
                    LyDoHuy = r.LyDoHuy
                };

                (string nhan, string loai) = LichHenHienThi.PhanLoaiBenhNhan(r.TrangThai, r.Ngay, r.GioKetThuc, now);
                item.NhanTrangThai = nhan;
                item.LoaiTrangThai = loai;

                if (loai == LichHenHienThi.LoaiHuy || loai == LichHenHienThi.LoaiCheckIn || loai == LichHenHienThi.LoaiDaQua)
                {
                    lichSu.Add(item);
                }
                else
                {
                    bool conTruocGio = batDau > now;
                    if (r.TrangThai == ClinicBookingStatuses.LichDaXacNhan)
                    {
                        item.CoTheHuy = conTruocGio;
                        item.CoTheDoi = conTruocGio;
                    }

                    sapToi.Add(item);
                }
            }

            sapToi = sapToi
                .OrderBy(x => x.NgayKham)
                .ThenBy(x => x.GioBatDau)
                .ToList();

            lichSu = lichSu
                .OrderByDescending(x => x.NgayKham)
                .ThenByDescending(x => x.GioBatDau)
                .ToList();

            BenhNhanIndexViewModel model = new()
            {
                ThongTin = thongTin,
                LichSapToi = sapToi,
                LichSu = lichSu,
                DiaDiemKham = _clinicInfo.Address,
                HotlineText = _clinicInfo.HotlineText,
                HotlineDialNumber = _clinicInfo.HotlineDialNumber,
                HomNay = ClinicTime.TodayVn().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            };

            if (doiLich.HasValue)
            {
                // Lịch phải nằm trong danh sách lịch của chính bệnh nhân và còn đổi được.
                LichHenBenhNhanViewModel? cu = sapToi
                    .FirstOrDefault(x => x.MaLichHen == doiLich.Value && x.CoTheDoi);

                if (cu == null)
                {
                    model.ThongBaoLoi = "Lịch hẹn này không thể đổi.";
                }
                else
                {
                    model.DoiLich = await BuildPanelDoiLichAsync(cu, maBacSiMoi, ngayDoi, maBenhNhan);
                }
            }

            return model;
        }

        // Dựng phần "Đổi lịch": danh sách bác sĩ cùng dịch vụ + ngày đang chọn + khung giờ trống của bác sĩ được chọn
        private async Task<DoiLichViewModel> BuildPanelDoiLichAsync(
            LichHenBenhNhanViewModel cu,
            int? maBacSiMoi,
            string? ngayDoi,
            int maBenhNhan)
        {
            var thongTinCu = await _context.LichHens
                .AsNoTracking()
                .Where(l => l.Id == cu.MaLichHen && l.MaBenhNhan == maBenhNhan)
                .Select(l => new
                {
                    l.MaBacSiDichVuNavigation.MaBacSi,
                    l.MaBacSiDichVuNavigation.MaDichVu
                })
                .FirstAsync();

            var dsBacSi = await _context.BacSiDichVus
                .AsNoTracking()
                .Where(x => x.MaDichVu == thongTinCu.MaDichVu
                            && x.TrangThai
                            && x.MaBacSiNavigation.TrangThai
                            && x.MaBacSiNavigation.MaTaiKhoanNavigation.TrangThai
                            && x.MaDichVuNavigation.TrangThai)
                .OrderBy(x => x.MaBacSiNavigation.HoTen)
                .Select(x => new
                {
                    x.MaBacSi,
                    x.MaBacSiNavigation.HoTen,
                    x.MaBacSiNavigation.HocVi
                })
                .ToListAsync();

            List<BacSiDoiLichItem> bacSis = dsBacSi
                .Select(b => new BacSiDoiLichItem
                {
                    Id = b.MaBacSi,
                    TenHienThi = string.IsNullOrWhiteSpace(b.HocVi) ? b.HoTen : $"{b.HocVi} {b.HoTen}"
                })
                .ToList();

            int maBacSiChon = maBacSiMoi ?? thongTinCu.MaBacSi;
            BacSiDoiLichItem? bacSiHopLe = bacSis.FirstOrDefault(b => b.Id == maBacSiChon);

            string tenBacSiCu = string.IsNullOrWhiteSpace(cu.HocVi) ? cu.TenBacSi : $"{cu.HocVi} {cu.TenBacSi}";

            // Nếu bác sĩ cũ đã ngừng nhận dịch vụ và người dùng chưa chọn bác sĩ khác, vẫn hiển thị trên dropdown để tránh trống
            if (bacSiHopLe == null && !maBacSiMoi.HasValue)
            {
                bacSis.Insert(0, new BacSiDoiLichItem
                {
                    Id = thongTinCu.MaBacSi,
                    TenHienThi = $"{tenBacSiCu} (Ngừng nhận lịch)"
                });
            }

            DoiLichViewModel panel = new()
            {
                MaLichHen = cu.MaLichHen,
                Nhan = $"#{cu.MaLichHen} ({cu.GioBatDau.ToString("HH:mm", CultureInfo.InvariantCulture)} {cu.NgayKham.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)})",
                TenDichVu = cu.TenDichVu,
                MaBacSiChon = maBacSiChon,
                TenBacSi = bacSiHopLe?.TenHienThi ?? tenBacSiCu,
                BacSis = bacSis
            };

            if (bacSiHopLe == null)
            {
                panel.Loi = maBacSiMoi.HasValue
                    ? "Bác sĩ được chọn không phụ trách dịch vụ này hoặc hiện không nhận lịch."
                    : "Bác sĩ hiện tại đã ngừng nhận dịch vụ này. Vui lòng chọn bác sĩ khác.";
                return panel;
            }

            if (string.IsNullOrWhiteSpace(ngayDoi))
            {
                return panel;
            }

            if (!DateOnly.TryParseExact(ngayDoi, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly ngay))
            {
                panel.Loi = "Ngày không hợp lệ.";
                return panel;
            }

            DateTime now = ClinicTime.NowVn();
            if (ngay < DateOnly.FromDateTime(now))
            {
                panel.Loi = "Không thể chọn ngày trong quá khứ.";
                return panel;
            }

            panel.NgayChon = ngay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            var slots = await _context.KhungGios
                .AsNoTracking()
                .Where(k => k.MaCaNavigation.MaBacSi == maBacSiChon
                            && k.MaCaNavigation.NgayLam == ngay
                            && k.MaCaNavigation.TrangThai == ClinicBookingStatuses.CaHoatDong
                            && k.TrangThai == ClinicBookingStatuses.KhungGioTrong)
                .OrderBy(k => k.GioBatDau)
                .Select(k => new { k.Id, k.GioBatDau, k.MaCaNavigation.LoaiCa })
                .ToListAsync();

            bool laHomNay = ngay == DateOnly.FromDateTime(now);
            TimeOnly gioHienTai = TimeOnly.FromDateTime(now);

            panel.KhungGios = slots
                .Where(k => !laHomNay || k.GioBatDau > gioHienTai)
                .Select(k => new KhungGioTrongItem
                {
                    Id = k.Id,
                    Gio = k.GioBatDau.ToString("HH:mm", CultureInfo.InvariantCulture),
                    Buoi = k.LoaiCa == ClinicBookingStatuses.CaChieu || k.GioBatDau >= new TimeOnly(12, 0) ? "Chiều" : "Sáng"
                }).ToList();

            return panel;
        }

        // ---------- Kiểm tra dữ liệu trùng ----------

        public Task<bool> EmailDaDuocSuDungAsync(int accountId, string email)
        {
            return _context.Accounts
                .AnyAsync(a => a.Id != accountId && a.Email == email);
        }

        public Task<bool> SoDienThoaiDaDuocSuDungAsync(int accountId, string soDienThoai)
        {
            return _context.Accounts
                .AnyAsync(a => a.Id != accountId && a.SoDienThoai == soDienThoai);
        }

        // ---------- Cập nhật hồ sơ ----------

        public async Task<KetQuaCapNhatHoSo> CapNhatThongTinAsync(
            int accountId,
            int maBenhNhan,
            string hoTen,
            DateOnly ngaySinh,
            string gioiTinh,
            string diaChi,
            string email,
            string soDienThoai)
        {
            // Chỉ lấy hồ sơ của chính bệnh nhân đang đăng nhập.
            BenhNhan? benhNhan = await _context.BenhNhans
                .Include(b => b.MaTaiKhoanNavigation)
                .FirstOrDefaultAsync(b => b.Id == maBenhNhan && b.MaTaiKhoan == accountId);

            if (benhNhan == null)
            {
                return KetQuaCapNhatHoSo.KhongTimThayBenhNhan;
            }

            // Chỉ gán các trường được phép sửa.
            benhNhan.HoTen = hoTen;
            benhNhan.NgaySinh = ngaySinh;
            benhNhan.GioiTinh = gioiTinh;
            benhNhan.DiaChi = diaChi;
            benhNhan.MaTaiKhoanNavigation.Email = email;
            benhNhan.MaTaiKhoanNavigation.SoDienThoai = soDienThoai;

            try
            {
                await _context.SaveChangesAsync();
                return KetQuaCapNhatHoSo.ThanhCong;
            }
            catch (DbUpdateException)
            {
                // CSDL có thể chặn trường hợp hai người cùng cập nhật một email/SĐT.
                _context.ChangeTracker.Clear();
                return KetQuaCapNhatHoSo.XungDotDuLieu;
            }
        }

        // ---------- Hủy lịch ----------

        // Trả về null nếu thành công; nếu thất bại thì trả về nội dung lỗi.
        public async Task<string?> HuyLichHenAsync(int maLichHen, int accountId, int maBenhNhan, string? lyDoHuy)
        {
            LichHen? lichHen = await TimLichHenCuaBenhNhanAsync(maLichHen, accountId, maBenhNhan);

            if (lichHen == null)
            {
                // Không tồn tại hoặc thuộc người khác: cùng một kết quả.
                return "Không tìm thấy lịch hẹn.";
            }

            string? loi = KiemTraDuocHuyHoacDoi(lichHen, "hủy");
            if (loi != null)
            {
                return loi;
            }

            lichHen.TrangThai = ClinicBookingStatuses.LichDaHuy;
            lichHen.NguoiHuy = "BenhNhan";
            lichHen.LyDoHuy = string.IsNullOrWhiteSpace(lyDoHuy) ? null : lyDoHuy.Trim();

            GiaiPhongKhungGio(lichHen.MaKhungGioNavigation);

            try
            {
                await _context.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();
                return "Không thể hủy lịch hẹn lúc này. Vui lòng thử lại.";
            }
        }

        public async Task<KetQuaDoiLichHen> DoiLichHenAsync(int maLichHen, int maKhungGioMoi, int accountId, int maBenhNhan)
        {
            LichHen? cu = await TimLichHenCuaBenhNhanAsync(maLichHen, accountId, maBenhNhan);
            if (cu == null)
            {
                return new KetQuaDoiLichHen(false, "Không tìm thấy lịch hẹn.", null, true);
            }

            string? loi = KiemTraDuocHuyHoacDoi(cu, "đổi");
            if (loi != null)
            {
                return new KetQuaDoiLichHen(false, loi, null);
            }

            KhungGio? slotMoi = await _context.KhungGios
                .Include(k => k.MaCaNavigation)
                .FirstOrDefaultAsync(k => k.Id == maKhungGioMoi);

            if (slotMoi == null)
            {
                return new KetQuaDoiLichHen(false, "Khung giờ không tồn tại.", null);
            }

            if (slotMoi.Id == cu.MaKhungGio)
            {
                return new KetQuaDoiLichHen(false, "Vui lòng chọn khung giờ khác với lịch hiện tại.", null);
            }

            CaLamViec ca = slotMoi.MaCaNavigation;
            if (ca.TrangThai != ClinicBookingStatuses.CaHoatDong)
            {
                return new KetQuaDoiLichHen(false, "Ca làm việc này hiện không nhận lịch.", null);
            }

            if (slotMoi.TrangThai != ClinicBookingStatuses.KhungGioTrong)
            {
                return new KetQuaDoiLichHen(false, "Khung giờ này vừa được đặt. Vui lòng chọn giờ khác.", null);
            }

            if (ca.NgayLam.ToDateTime(slotMoi.GioBatDau) <= ClinicTime.NowVn())
            {
                return new KetQuaDoiLichHen(false, "Khung giờ này đã qua. Vui lòng chọn giờ khác.", null);
            }

            // Kiểm tra bác sĩ của khung giờ mới có phụ trách đúng dịch vụ của lịch cũ hay không
            int maDichVu = cu.MaBacSiDichVuNavigation.MaDichVu;
            BacSiDichVu? bacSiDichVuMoi = await _context.BacSiDichVus
                .FirstOrDefaultAsync(x => x.MaBacSi == ca.MaBacSi
                                          && x.MaDichVu == maDichVu
                                          && x.TrangThai
                                          && x.MaBacSiNavigation.TrangThai
                                          && x.MaBacSiNavigation.MaTaiKhoanNavigation.TrangThai
                                          && x.MaDichVuNavigation.TrangThai);

            if (bacSiDichVuMoi == null)
            {
                return new KetQuaDoiLichHen(
                    false, "Bác sĩ này không phụ trách dịch vụ đã đặt hoặc hiện không nhận lịch.", null);
            }

            LichHen moi = new()
            {
                MaBenhNhan = cu.MaBenhNhan,
                MaBacSiDichVu = bacSiDichVuMoi.Id, // Trỏ sang BacSiDichVu của bác sĩ mới
                MaKhungGio = slotMoi.Id,
                MoTaTinhTrang = cu.MoTaTinhTrang,
                GiaKham = cu.GiaKham,
                TrangThai = ClinicBookingStatuses.LichDaXacNhan,
                NgayTao = ClinicTime.NowVn()
            };

            _context.LichHens.Add(moi);
            slotMoi.TrangThai = ClinicBookingStatuses.KhungGioDaDat;

            cu.TrangThai = ClinicBookingStatuses.LichDaHuy;
            cu.NguoiHuy = "BenhNhan";
            cu.LyDoHuy = "Đổi lịch hẹn";
            cu.MaLichHenMoiNavigation = moi;
            GiaiPhongKhungGio(cu.MaKhungGioNavigation);

            try
            {
                await _context.SaveChangesAsync();
                return new KetQuaDoiLichHen(true, null, moi.Id);
            }
            catch (DbUpdateException)
            {
                // Ràng buộc CSDL ngăn hai người đặt cùng một khung giờ.
                _context.ChangeTracker.Clear();
                return new KetQuaDoiLichHen(
                    false, "Khung giờ này vừa được đặt. Vui lòng chọn giờ khác.", null);
            }
        }

        // ---------- Helper dùng chung trong Service ----------

        // Chỉ lấy lịch hẹn thuộc đúng bệnh nhân và tài khoản đang đăng nhập.
        private Task<LichHen?> TimLichHenCuaBenhNhanAsync(int maLichHen, int accountId, int maBenhNhan)
        {
            return _context.LichHens
                .Include(l => l.MaBacSiDichVuNavigation)
                .Include(l => l.MaKhungGioNavigation)
                    .ThenInclude(k => k.MaCaNavigation)
                .FirstOrDefaultAsync(l => l.Id == maLichHen
                                          && l.MaBenhNhan == maBenhNhan
                                          && l.MaBenhNhanNavigation.MaTaiKhoan == accountId);
        }

        // Điều kiện chung của hủy và đổi: lịch phải đang DaXacNhan và chưa đến giờ khám.
        private static string? KiemTraDuocHuyHoacDoi(LichHen lichHen, string hanhDong)
        {
            if (lichHen.TrangThai == ClinicBookingStatuses.LichDaHuy)
            {
                return "Lịch hẹn này đã được hủy trước đó.";
            }

            if (lichHen.TrangThai != ClinicBookingStatuses.LichDaXacNhan)
            {
                return $"Lịch hẹn ở trạng thái hiện tại không thể {hanhDong}.";
            }

            KhungGio slot = lichHen.MaKhungGioNavigation;
            if (slot.MaCaNavigation.NgayLam.ToDateTime(slot.GioBatDau) <= ClinicTime.NowVn())
            {
                return $"Lịch hẹn đã đến hoặc qua giờ khám, không thể {hanhDong}.";
            }

            return null;
        }

        // Trả khung giờ về Trong; không đụng vào khung giờ bác sĩ đã khóa.
        private static void GiaiPhongKhungGio(KhungGio slot)
        {
            if (slot.TrangThai == ClinicBookingStatuses.KhungGioDaDat)
            {
                slot.TrangThai = ClinicBookingStatuses.KhungGioTrong;
            }
        }
    }
}