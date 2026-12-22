using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Website_DatLichPhongKham.Models;
using Website_DatLichPhongKham.Services;

namespace Website_DatLichPhongKham.Controllers;  
[Authorize(Roles = "1")]
public class QuanTriController : Controller
{
    private readonly LichLamViecService _lichLamViec;
    private readonly QuanTriService _QuanTriService;
    private readonly DonBaoBanService _donBaoBanService;

    public QuanTriController(LichLamViecService lichLamViec, QuanTriService QuanTriService, DonBaoBanService donBaoBanService)
    {
        _lichLamViec = lichLamViec;
        _QuanTriService = QuanTriService;
        _donBaoBanService = donBaoBanService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? ngay, int? maBacSi, string? q)
    {
        DateOnly ngayXem = ngay ?? ClinicTime.TodayVn();

        LichLamViecPageViewModel model = await _lichLamViec.LayLichAsync(ngayXem, maBacSi, q);

        // Nếu đã từ 17:30 trở đi thì NgayToiThieuTaoCa tự động là ngày hôm sau
        DateOnly ngayMacDinh = ngayXem < model.NgayToiThieuTaoCa
            ? model.NgayToiThieuTaoCa
            : ngayXem;

        // Nếu tạo ca ngay trong hôm nay và đã qua 12:00 trưa thì gợi ý sẵn ca Chiều
        DateTime nowVn = ClinicTime.NowVn();
        bool goiYCaChieu = ngayMacDinh == model.HomNay
                            && TimeOnly.FromDateTime(nowVn) >= new TimeOnly(12, 0);

        model.TaoCa = new TaoCaViewModel
        {
            NgayLam = ngayMacDinh,
            MaBacSi = maBacSi ?? 0,
            LoaiCa = goiYCaChieu ? ClinicBookingStatuses.CaChieu : ClinicBookingStatuses.CaSang,
            TrangThai = ClinicBookingStatuses.CaHoatDong,
            GioBatDau = goiYCaChieu ? new TimeOnly(13, 30) : new TimeOnly(8, 0),
            GioKetThuc = goiYCaChieu ? new TimeOnly(17, 30) : new TimeOnly(12, 0)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoCa([FromForm] TaoCaViewModel model)
    {
        if (!ModelState.IsValid)
        {
            List<string> loi = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) || e.ErrorMessage.StartsWith("The value")
                    ? "Giá trị nhập không hợp lệ."
                    : e.ErrorMessage)
                .Distinct()
                .ToList();

            return Json(new { ok = false, message = "Vui lòng kiểm tra lại thông tin.", errors = loi });
        }

        KetQuaTaoCa ketQua = await _lichLamViec.TaoCaAsync(model);

        if (!ketQua.ThanhCong)
        {
            return Json(new { ok = false, message = ketQua.Message, errors = new[] { ketQua.Message } });
        }

        string redirectUrl = Url.Action(nameof(Index), new { ngay = model.NgayLam!.Value.ToString("yyyy-MM-dd") })!;
        return Json(new { ok = true, message = ketQua.Message, redirectUrl });
    }

    [HttpGet]
    public async Task<IActionResult> QuanLyLichHen(string? ngay, string? trangThai, string? q, int trang = 1)
    {
        QuanLyLichHenPageViewModel model = await _QuanTriService.LayDanhSachAsync(ngay, trangThai, q, trang);
        model.ThongBao = TempData["ThongBaoThanhCong"] as string;
        model.ThongBaoLoi = TempData["ThongBaoLoi"] as string;
        return View("quanLyLichHen", model);
    }

    [HttpGet]
    public async Task<IActionResult> HoSoBenhNhan(int id, string? ngay, string? trangThai, string? q, int trang = 1)
    {
        HoSoBenhNhanQuanTriViewModel? model = await _QuanTriService.LayHoSoBenhNhanAsync(id);
        if (model == null)
        {
            TempData["ThongBaoLoi"] = "Không tìm thấy hồ sơ bệnh nhân.";
            return RedirectToAction(nameof(QuanLyLichHen), new { ngay, trangThai, q, trang });
        }

        model.Ngay = ngay;
        model.TrangThai = trangThai;
        model.Q = q;
        model.Trang = trang;
        return View("hoSoBenhNhan", model);
    }

    [HttpGet]
    public async Task<IActionResult> ChiTietDeXuat(int maLichHen)
    {
        if (!await _QuanTriService.TonTaiLichHenAsync(maLichHen))
        {
            return Json(new { ok = false, message = "Không tìm thấy lịch hẹn." });
        }

        List<DeXuatDoiLichItem> ds = await _QuanTriService.LayDeXuatTheoLichHenAsync(maLichHen);
        return Json(new
        {
            ok = true,
            maLichHen,
            items = ds.Select(d => new
            {
                d.Id,
                ngayMoi = d.NgayMoi.ToString("dd/MM/yyyy"),
                gioMoi = $"{d.GioBatDau:HH\\:mm} - {d.GioKetThuc:HH\\:mm}",
                bacSiMoi = string.IsNullOrWhiteSpace(d.HocVi) ? d.TenBacSi : $"{d.HocVi} {d.TenBacSi}",
                hetHan = d.HetHan.ToString("dd/MM/yyyy HH:mm"),
                d.TrangThai,
                d.NhanTrangThai
            })
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int maLichHen, string? ngay, string? trangThai, string? q, int trang = 1)
    {
        KetQuaCheckIn ketQua = await _QuanTriService.CheckInAsync(maLichHen);
        if (ketQua.ThanhCong)
        {
            TempData["ThongBaoThanhCong"] = ketQua.Message;
        }
        else
        {
            TempData["ThongBaoLoi"] = ketQua.Message;
        }

        return RedirectToAction(nameof(QuanLyLichHen), new { ngay, trangThai, q, trang });
    }

    // ---- Duyệt đơn báo bận đột xuất của bác sĩ
    [HttpGet]
    public async Task<IActionResult> DuyetDonBaoBan(string? trangThai)
    {
        DuyetDonBaoBanPageViewModel model = await _donBaoBanService.LayDonBaoBanAsync(trangThai);
        model.ThongBao = TempData["ThongBaoThanhCong"] as string;
        model.ThongBaoLoi = TempData["ThongBaoLoi"] as string;
        return View("duyetDonBaoBan", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PheDuyetDonBaoBan(int maDon, string? trangThai)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTaiKhoan))
        {
            return Challenge();
        }

        KetQuaXuLyDonBaoBan ketQua = await _donBaoBanService.PheDuyetDonBaoBanAsync(maDon, maTaiKhoan, $"{Request.Scheme}://{Request.Host}");
        TempData[ketQua.ThanhCong ? "ThongBaoThanhCong" : "ThongBaoLoi"] = ketQua.Message;
        return RedirectToAction(nameof(DuyetDonBaoBan), new { trangThai });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TuChoiDonBaoBan(int maDon, string? lyDoTuChoi, string? trangThai)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTaiKhoan))
        {
            return Challenge();
        }

        KetQuaXuLyDonBaoBan ketQua = await _donBaoBanService.TuChoiDonBaoBanAsync(maDon, maTaiKhoan, lyDoTuChoi);
        TempData[ketQua.ThanhCong ? "ThongBaoThanhCong" : "ThongBaoLoi"] = ketQua.Message;
        return RedirectToAction(nameof(DuyetDonBaoBan), new { trangThai });
    }
}
