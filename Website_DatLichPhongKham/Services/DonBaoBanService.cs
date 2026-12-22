using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Services
{
    public class DonBaoBanService
    {
        private const int SoDeXuatToiDa = 3;
        private const int SoGioHetHanDeXuat = 24;
        private const int KichThuocPoolDeXuat = 60;
        private const int SoDonToiDa = 50;
        private const int DoDaiLyDoToiDa = 255;

        private readonly QlDatLichPhongKhamContext _context;
        private readonly IEmailSender _email;
        private readonly ClinicInfoOptions _clinic;

        private sealed record LichBiAnhHuong(LichHen Lich, KhungGio Khung);
        private sealed record ThongTinEmail(int MaLichHen, string TenBenhNhan, string Email, string TenDichVu);

        public DonBaoBanService(QlDatLichPhongKhamContext context, IEmailSender email, IOptions<ClinicInfoOptions> clinic)
        {
            _context = context;
            _email = email;
            _clinic = clinic.Value;
        }

        public async Task<DuyetDonBaoBanPageViewModel> LayDonBaoBanAsync(string? trangThai)
        {
            DateTime now = ClinicTime.NowVn();
            DateOnly homNay = DateOnly.FromDateTime(now);
            TimeOnly gioNow = TimeOnly.FromDateTime(now);

            bool tatCa = string.Equals(trangThai, ClinicBookingStatuses.BoLocTatCaNgay, StringComparison.OrdinalIgnoreCase);
            string loc = trangThai switch
            {
                ClinicBookingStatuses.DonDaDuyet => ClinicBookingStatuses.DonDaDuyet,
                ClinicBookingStatuses.DonTuChoi => ClinicBookingStatuses.DonTuChoi,
                ClinicBookingStatuses.DonDaHuy => ClinicBookingStatuses.DonDaHuy,
                _ => tatCa ? ClinicBookingStatuses.BoLocTatCaNgay : ClinicBookingStatuses.DonChoDuyet
            };

            var demTheoTrangThai = await _context.DonBaoBans.AsNoTracking()
                .GroupBy(d => d.TrangThai)
                .Select(g => new { TrangThai = g.Key, So = g.Count() })
                .ToListAsync();
            int Dem(string tt) => demTheoTrangThai.Where(x => x.TrangThai == tt).Sum(x => x.So);

            IQueryable<DonBaoBan> q = _context.DonBaoBans.AsNoTracking();
            if (loc != ClinicBookingStatuses.BoLocTatCaNgay)
            {
                q = q.Where(d => d.TrangThai == loc);
            }

            var rowsDb = await q
                .OrderBy(d => d.TrangThai == ClinicBookingStatuses.DonChoDuyet ? 0 : 1)
                .ThenBy(d => d.NgayBan).ThenBy(d => d.GioBatDau)
                .Take(SoDonToiDa)
                .Select(d => new
                {
                    d.Id,
                    d.MaBacSi,
                    TenBacSi = d.MaBacSiNavigation.HoTen,
                    HocVi = d.MaBacSiNavigation.HocVi,
                    d.NgayBan,
                    d.GioBatDau,
                    d.GioKetThuc,
                    d.LyDo,
                    d.TrangThai,
                    d.NgayTao,
                    d.NgayXuLy,
                    d.LyDoTuChoi,
                    d.SoKhungKhoa,
                    d.SoLichDoiLich
                })
                .ToListAsync();

            List<DonBaoBanQuanTriRow> rows = new();
            foreach (var d in rowsDb)
            {
                (string nhan, string loai) = DonBaoBanHienThi.PhanLoai(d.TrangThai);
                var row = new DonBaoBanQuanTriRow
                {
                    Id = d.Id,
                    MaBacSi = d.MaBacSi,
                    TenBacSi = d.TenBacSi,
                    HocVi = d.HocVi,
                    Ngay = d.NgayBan,
                    GioBatDau = d.GioBatDau,
                    GioKetThuc = d.GioKetThuc,
                    LyDo = d.LyDo,
                    TrangThai = d.TrangThai,
                    NhanTrangThai = nhan,
                    LoaiTrangThai = loai,
                    NgayTao = d.NgayTao,
                    NgayXuLy = d.NgayXuLy,
                    LyDoTuChoi = d.LyDoTuChoi,
                    SoKhungKhoa = d.SoKhungKhoa,
                    SoLichDoiLich = d.SoLichDoiLich
                };

                if (d.TrangThai == ClinicBookingStatuses.DonChoDuyet)
                {
                    // Tác động nếu duyệt ngay lúc này.
                    int maBacSi = d.MaBacSi;
                    DateOnly ngay = d.NgayBan;
                    TimeOnly gioA = d.GioBatDau;
                    TimeOnly gioB = d.GioKetThuc;
                    bool laHomNay = ngay == homNay;

                    var khung = await _context.KhungGios.AsNoTracking()
                        .Where(k => k.MaCaNavigation.MaBacSi == maBacSi
                                    && k.MaCaNavigation.NgayLam == ngay
                                    && k.MaCaNavigation.TrangThai == ClinicBookingStatuses.CaHoatDong
                                    && k.GioBatDau >= gioA && k.GioKetThuc <= gioB
                                    && (!laHomNay || k.GioKetThuc > gioNow))
                        .Select(k => new { k.Id, k.TrangThai })
                        .ToListAsync();

                    row.SoKhungTrong = khung.Count(k => k.TrangThai == ClinicBookingStatuses.KhungGioTrong);
                    List<int> daDatIds = khung.Where(k => k.TrangThai == ClinicBookingStatuses.KhungGioDaDat).Select(k => k.Id).ToList();
                    row.SoLichAnhHuong = daDatIds.Count == 0
                        ? 0
                        : await _context.LichHens.AsNoTracking()
                            .CountAsync(l => daDatIds.Contains(l.MaKhungGio) && l.TrangThai == ClinicBookingStatuses.LichDaXacNhan);
                }

                rows.Add(row);
            }

            return new DuyetDonBaoBanPageViewModel
            {
                HomNay = homNay,
                TrangThai = loc,
                SoChoDuyet = Dem(ClinicBookingStatuses.DonChoDuyet),
                SoDaDuyet = Dem(ClinicBookingStatuses.DonDaDuyet),
                SoTuChoi = Dem(ClinicBookingStatuses.DonTuChoi),
                SoDaHuy = Dem(ClinicBookingStatuses.DonDaHuy),
                Rows = rows
            };
        }

        public async Task<KetQuaXuLyDonBaoBan> TuChoiDonBaoBanAsync(int maDon, int maTaiKhoanAdmin, string? lyDoTuChoi)
        {
            lyDoTuChoi = lyDoTuChoi?.Trim();
            if (string.IsNullOrEmpty(lyDoTuChoi))
            {
                return new KetQuaXuLyDonBaoBan { Message = "Vui lòng nhập lý do từ chối." };
            }
            if (lyDoTuChoi.Length > DoDaiLyDoToiDa)
            {
                return new KetQuaXuLyDonBaoBan { Message = $"Lý do từ chối tối đa {DoDaiLyDoToiDa} ký tự." };
            }

            int soDong = await _context.DonBaoBans
                .Where(d => d.Id == maDon && d.TrangThai == ClinicBookingStatuses.DonChoDuyet)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(d => d.TrangThai, ClinicBookingStatuses.DonTuChoi)
                    .SetProperty(d => d.LyDoTuChoi, lyDoTuChoi)
                    .SetProperty(d => d.MaTaiKhoanXuLy, (int?)maTaiKhoanAdmin)
                    .SetProperty(d => d.NgayXuLy, (DateTime?)ClinicTime.NowVn()));

            return soDong > 0
                ? new KetQuaXuLyDonBaoBan { ThanhCong = true, Message = "Đã từ chối đơn báo bận #" + maDon + ". Lịch làm việc giữ nguyên." }
                : new KetQuaXuLyDonBaoBan { Message = "Không thể từ chối: đơn không tồn tại hoặc đã được xử lý." };
        }

        // Duyệt đơn = khóa khung + chuyển lịch ảnh hưởng sang ChoDoiLich + tạo đề xuất + gửi email.
        public async Task<KetQuaXuLyDonBaoBan> PheDuyetDonBaoBanAsync(int maDon, int maTaiKhoanAdmin, string baseUrl)
        {
            DateTime now = ClinicTime.NowVn();
            DateOnly homNay = DateOnly.FromDateTime(now);
            TimeOnly gioHienTai = TimeOnly.FromDateTime(now);

            var don = await _context.DonBaoBans.AsNoTracking()
                .Where(d => d.Id == maDon)
                .Select(d => new
                {
                    d.Id,
                    d.MaBacSi,
                    d.NgayBan,
                    d.GioBatDau,
                    d.GioKetThuc,
                    d.LyDo,
                    d.TrangThai,
                    TenBacSi = d.MaBacSiNavigation.HoTen,
                    HocVi = d.MaBacSiNavigation.HocVi
                })
                .FirstOrDefaultAsync();

            if (don == null)
            {
                return new KetQuaXuLyDonBaoBan { Message = "Không tìm thấy đơn báo bận." };
            }
            if (don.TrangThai != ClinicBookingStatuses.DonChoDuyet)
            {
                return new KetQuaXuLyDonBaoBan { Message = "Đơn đã được xử lý trước đó." };
            }
            if (don.NgayBan < homNay)
            {
                return new KetQuaXuLyDonBaoBan { Message = "Đơn đã quá ngày, không thể duyệt. Hãy từ chối đơn." };
            }

            int maBacSi = don.MaBacSi;
            DateOnly ngay = don.NgayBan;
            TimeOnly gioA = don.GioBatDau;
            TimeOnly gioB = don.GioKetThuc;
            bool laHomNay = ngay == homNay;
            string tenBacSi = string.IsNullOrWhiteSpace(don.HocVi) ? don.TenBacSi : $"{don.HocVi} {don.TenBacSi}";

            int soKhungKhoa = 0;
            int soGiuNguyen = 0;
            List<LichBiAnhHuong> biAnhHuong = new();
            Dictionary<int, ThongBao> thongBaoTheoLich = new();
            Dictionary<int, DateTime> hetHanTheoLich = new();
            Dictionary<int, List<(DateOnly Ngay, TimeOnly Gio)>> goiYTheoLich = new();

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                // Nhận đơn bằng UPDATE có điều kiện: hai quản trị viên bấm cùng lúc thì chỉ một người xử lý được.
                int daNhan = await _context.DonBaoBans
                    .Where(d => d.Id == maDon && d.TrangThai == ClinicBookingStatuses.DonChoDuyet)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(d => d.TrangThai, ClinicBookingStatuses.DonDaDuyet)
                        .SetProperty(d => d.MaTaiKhoanXuLy, (int?)maTaiKhoanAdmin)
                        .SetProperty(d => d.NgayXuLy, (DateTime?)now));
                if (daNhan == 0)
                {
                    await tx.RollbackAsync();
                    return new KetQuaXuLyDonBaoBan { Message = "Đơn vừa được xử lý bởi người khác." };
                }

                List<int> caIds = await _context.CaLamViecs
                    .Where(c => c.MaBacSi == maBacSi && c.NgayLam == ngay && c.TrangThai == ClinicBookingStatuses.CaHoatDong)
                    .Select(c => c.Id)
                    .ToListAsync();

                // Bước 1: khóa khung còn trống (UPDATE có điều kiện, tránh đua với bệnh nhân đang đặt).
                soKhungKhoa = await _context.KhungGios
                    .Where(k => caIds.Contains(k.MaCa)
                                && k.GioBatDau >= gioA && k.GioKetThuc <= gioB
                                && (!laHomNay || k.GioKetThuc > gioHienTai)
                                && k.TrangThai == ClinicBookingStatuses.KhungGioTrong)
                    .ExecuteUpdateAsync(s => 
                        s.SetProperty(k => k.TrangThai, ClinicBookingStatuses.KhungGioKhoa)
                        .SetProperty(k => k.LyDoKhoa, don.LyDo)
                    );


                // Bước 2: đọc lại các khung DaDat (sau bước 1, nên không sót khung vừa được đặt).
                List<KhungGio> khungDaDat = await _context.KhungGios
                    .Where(k => caIds.Contains(k.MaCa)
                                && k.GioBatDau >= gioA && k.GioKetThuc <= gioB
                                && (!laHomNay || k.GioKetThuc > gioHienTai)
                                && k.TrangThai == ClinicBookingStatuses.KhungGioDaDat)
                    .ToListAsync();

                List<int> daDatIds = khungDaDat.Select(k => k.Id).ToList();
                List<LichHen> lichs = await _context.LichHens
                    .Where(l => daDatIds.Contains(l.MaKhungGio) && l.TrangThai != ClinicBookingStatuses.LichDaHuy)
                    .ToListAsync();

                foreach (KhungGio khung in khungDaDat)
                {
                    LichHen? lich = lichs.FirstOrDefault(l => l.MaKhungGio == khung.Id);

                    if (lich == null)
                    {
                        // Dữ liệu lệch: khung DaDat nhưng không có lịch giữ → khóa luôn.
                        khung.TrangThai = ClinicBookingStatuses.KhungGioKhoa;
                        khung.LyDoKhoa = don.LyDo;
                        soKhungKhoa++;
                        continue;
                    }

                    if (lich.TrangThai != ClinicBookingStatuses.LichDaXacNhan)
                    {
                        // DaCheckIn / DaKham / VangMat / ChoDoiLich: không đụng.
                        soGiuNguyen++;
                        continue;
                    }

                    khung.TrangThai = ClinicBookingStatuses.KhungGioKhoa;
                    khung.LyDoKhoa = tenBacSi + " bận đột xuất: " + don.LyDo;
                    lich.TrangThai = ClinicBookingStatuses.LichChoDoiLich;
                    lich.TokenDoiLich = TaoToken();
                    biAnhHuong.Add(new LichBiAnhHuong(lich, khung));
                    soKhungKhoa++;
                }

                if (soKhungKhoa == 0 && soGiuNguyen == 0)
                {
                    await tx.RollbackAsync();
                    return new KetQuaXuLyDonBaoBan
                    {
                        Message = "Không còn khung giờ nào để khóa trong khoảng này (đã qua giờ hoặc đã bị khóa). Hãy từ chối đơn."
                    };
                }

                // Bước 3: đề xuất khung thay thế (cùng bác sĩ + cùng dịch vụ), mỗi lịch tối đa 3 khung.
                if (biAnhHuong.Count > 0)
                {
                    var pool = await _context.KhungGios
                        .AsNoTracking()
                        .Where(k => k.TrangThai == ClinicBookingStatuses.KhungGioTrong
                                    && k.MaCaNavigation.MaBacSi == maBacSi
                                    && k.MaCaNavigation.TrangThai == ClinicBookingStatuses.CaHoatDong
                                    && (k.MaCaNavigation.NgayLam > homNay
                                        || (k.MaCaNavigation.NgayLam == homNay && k.GioBatDau > gioHienTai)))
                        .OrderBy(k => k.MaCaNavigation.NgayLam).ThenBy(k => k.GioBatDau)
                        .Take(KichThuocPoolDeXuat)
                        .Select(k => new { k.Id, Ngay = k.MaCaNavigation.NgayLam, k.GioBatDau })
                        .ToListAsync();

                    HashSet<int> daDung = new();

                    foreach (LichBiAnhHuong a in biAnhHuong.OrderBy(x => x.Khung.GioBatDau))
                    {
                        DateTime gioKhamCu = ngay.ToDateTime(a.Khung.GioBatDau);
                        DateTime hetHan = now.AddHours(SoGioHetHanDeXuat);
                        if (gioKhamCu < hetHan) hetHan = gioKhamCu;
                        if (hetHan <= now) hetHan = now.AddHours(1);
                        hetHanTheoLich[a.Lich.Id] = hetHan;

                        // Ưu tiên khung chưa đề xuất cho người khác để bệnh nhân không tranh nhau cùng một khung.
                        var chon = pool.Where(x => !daDung.Contains(x.Id)).Take(SoDeXuatToiDa).ToList();
                        if (chon.Count < SoDeXuatToiDa)
                        {
                            chon.AddRange(pool.Where(x => daDung.Contains(x.Id)).Take(SoDeXuatToiDa - chon.Count));
                        }

                        List<(DateOnly Ngay, TimeOnly Gio)> goiY = new();
                        foreach (var khungMoi in chon)
                        {
                            daDung.Add(khungMoi.Id);
                            _context.DeXuatDoiLiches.Add(new DeXuatDoiLich
                            {
                                MaLichHenCu = a.Lich.Id,
                                MaKhungGioMoi = khungMoi.Id,
                                MaBacSiDichVuMoi = a.Lich.MaBacSiDichVu,
                                HetHan = hetHan,
                                TrangThai = ClinicBookingStatuses.DeXuatChoPhanHoi
                            });
                            goiY.Add((khungMoi.Ngay, khungMoi.GioBatDau));
                        }
                        goiYTheoLich[a.Lich.Id] = goiY;

                        var tb = new ThongBao
                        {
                            MaLichHen = a.Lich.Id,
                            Kenh = ClinicBookingStatuses.ThongBaoKenhEmail,
                            Loai = ClinicBookingStatuses.ThongBaoLoaiDoiLich,
                            NoiDung = $"Lịch #{a.Lich.Id} ngày {ngay:dd/MM/yyyy} {a.Khung.GioBatDau:HH\\:mm} cần đổi do bác sĩ bận đột xuất.",
                            ThoiDiemDuKien = now,
                            TrangThaiGui = ClinicBookingStatuses.ThongBaoChoGui,
                            SoLanThu = 0
                        };
                        _context.ThongBaos.Add(tb);
                        thongBaoTheoLich[a.Lich.Id] = tb;
                    }
                }

                await _context.SaveChangesAsync();

                // Lưu kết quả xử lý lên đơn để bác sĩ và quản trị viên xem lại.
                int soKhung = soKhungKhoa;
                int soLich = biAnhHuong.Count;
                await _context.DonBaoBans
                    .Where(d => d.Id == maDon)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(d => d.SoKhungKhoa, (int?)soKhung)
                        .SetProperty(d => d.SoLichDoiLich, (int?)soLich));

                await tx.CommitAsync();
            }
            catch (Exception)
            {
                await tx.RollbackAsync();
                _context.ChangeTracker.Clear();
                return new KetQuaXuLyDonBaoBan { Message = "Không thể duyệt đơn lúc này. Vui lòng thử lại." };
            }

            // Gửi email SAU khi commit: lỗi SMTP không làm mất việc khóa khung; kết quả gửi ghi vào ThongBao.
            int soEmailOk = 0, soEmailLoi = 0;
            if (biAnhHuong.Count > 0)
            {
                List<int> lichIds = biAnhHuong.Select(a => a.Lich.Id).ToList();
                List<ThongTinEmail> thongTin = await _context.LichHens
                    .AsNoTracking()
                    .Where(l => lichIds.Contains(l.Id))
                    .Select(l => new ThongTinEmail(
                        l.Id,
                        l.MaBenhNhanNavigation.HoTen,
                        l.MaBenhNhanNavigation.MaTaiKhoanNavigation.Email,
                        l.MaBacSiDichVuNavigation.MaDichVuNavigation.TenDichVu))
                    .ToListAsync();

                foreach (LichBiAnhHuong a in biAnhHuong)
                {
                    ThongBao tb = thongBaoTheoLich[a.Lich.Id];
                    ThongTinEmail? tt = thongTin.FirstOrDefault(x => x.MaLichHen == a.Lich.Id);

                    if (tt == null || string.IsNullOrWhiteSpace(tt.Email))
                    {
                        tb.TrangThaiGui = ClinicBookingStatuses.ThongBaoLoi;
                        tb.LoiGui = "Bệnh nhân không có email.";
                        soEmailLoi++;
                        continue;
                    }

                    string html = DungNoiDungEmail(
                        tt.TenBenhNhan, tt.TenDichVu, tenBacSi, ngay, a.Khung.GioBatDau, a.Khung.GioKetThuc,
                        goiYTheoLich.GetValueOrDefault(a.Lich.Id) ?? new(), hetHanTheoLich[a.Lich.Id],
                        $"{baseUrl.TrimEnd('/')}/DoiLich/ChonDeXuat?token={a.Lich.TokenDoiLich}");

                    var (ok, loi) = await _email.GuiAsync(tt.Email, "Thông báo đổi lịch khám", html);
                    tb.SoLanThu = 1;
                    if (ok)
                    {
                        tb.TrangThaiGui = ClinicBookingStatuses.ThongBaoDaGui;
                        tb.ThoiDiemGui = ClinicTime.NowVn();
                        soEmailOk++;
                    }
                    else
                    {
                        tb.TrangThaiGui = ClinicBookingStatuses.ThongBaoLoi;
                        tb.LoiGui = loi;
                        soEmailLoi++;
                    }
                }

                await _context.SaveChangesAsync();
            }

            StringBuilder msg = new($"Đã duyệt đơn #{maDon}: khóa {soKhungKhoa} khung giờ.");
            if (biAnhHuong.Count > 0)
            {
                msg.Append($" {biAnhHuong.Count} lịch hẹn chuyển sang chờ đổi lịch (email: {soEmailOk} đã gửi");
                msg.Append(soEmailLoi > 0 ? $", {soEmailLoi} lỗi, xem bảng ThongBao)." : ").");
            }
            if (soGiuNguyen > 0)
            {
                msg.Append($" {soGiuNguyen} lịch đã check-in/đã khám được giữ nguyên.");
            }

            return new KetQuaXuLyDonBaoBan { ThanhCong = true, Message = msg.ToString() };
        }

        private static string TaoToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

        // Không đưa lý do báo bận vào email (thông tin nội bộ của bác sĩ).
        private string DungNoiDungEmail(
            string tenBenhNhan, string tenDichVu, string tenBacSi,
            DateOnly ngay, TimeOnly gioBatDau, TimeOnly gioKetThuc,
            List<(DateOnly Ngay, TimeOnly Gio)> goiY, DateTime hetHan, string linkDoiLich)
        {
            static string E(string s) => WebUtility.HtmlEncode(s);

            StringBuilder sb = new();
            sb.Append($"<p>Chào {E(tenBenhNhan)},</p>");
            sb.Append($"<p>Rất tiếc, bác sĩ <b>{E(tenBacSi)}</b> có việc đột xuất nên không thể thực hiện lịch khám <b>{E(tenDichVu)}</b> của bạn lúc <b>{gioBatDau:HH\\:mm} - {gioKetThuc:HH\\:mm}</b> ngày <b>{ngay:dd/MM/yyyy}</b>.</p>");

            if (goiY.Count > 0)
            {
                sb.Append("<p>Phòng khám đề xuất các khung giờ thay thế với cùng bác sĩ:</p><ul>");
                foreach (var g in goiY)
                {
                    sb.Append($"<li>{g.Gio:HH\\:mm} ngày {g.Ngay:dd/MM/yyyy}</li>");
                }
                sb.Append($"</ul><p>Đề xuất có hiệu lực đến <b>{hetHan:HH\\:mm dd/MM/yyyy}</b>.</p>");
                sb.Append($"<p><a href=\"{E(linkDoiLich)}\" style=\"display:inline-block;padding:10px 20px;background:#00685f;color:#ffffff;text-decoration:none;border-radius:8px;font-weight:bold\">Chọn khung giờ mới</a></p>");
                sb.Append($"<p style=\"font-size:12px;color:#6d7a77\">Nếu nút không bấm được, hãy sao chép liên kết sau vào trình duyệt:<br/>{E(linkDoiLich)}</p>");
            }
            else
            {
                sb.Append("<p>Hiện chưa có khung giờ trống phù hợp, phòng khám sẽ liên hệ để sắp xếp lại.</p>");
            }

            sb.Append("<p>Lịch cũ của bạn đang được giữ ở trạng thái chờ đổi lịch, bạn không bị tính phí.");
            if (_clinic.HasHotline)
            {
                sb.Append($" Vui lòng gọi <b>{E(_clinic.HotlineText)}</b> để được hỗ trợ.");
            }
            sb.Append("</p>");
            sb.Append($"<p>Xin lỗi vì sự bất tiện này.<br/>{E(_clinic.ClinicName)}</p>");
            return sb.ToString();
        }
    }
}
