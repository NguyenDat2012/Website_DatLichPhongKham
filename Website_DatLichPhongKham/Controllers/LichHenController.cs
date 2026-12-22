using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Website_DatLichPhongKham.Models;
using Website_DatLichPhongKham.Services;

namespace Website_DatLichPhongKham.Controllers;

public class LichHenController : Controller
{
    private readonly LichHenService _lichHenService;

    public LichHenController(LichHenService lichHenService)
    {
        _lichHenService = lichHenService;
    }

    [HttpGet]
    public async Task<IActionResult> DatLich(int? maDichVu, int? maBacSi, string? tuanBatDau, string? ngay)
    {
        bool laGoiNgam = Request.Headers["X-Requested-With"] == "XMLHttpRequest";
        if (User.Identity?.IsAuthenticated != true)
        {
            if (laGoiNgam)
            {
                return Unauthorized();
            }

            // Đường dẫn + query hiện tại, ví dụ /LichHen/DatLich?maDichVu=3
            string quayLai = Request.Path + Request.QueryString;
            return View("canDangNhap", quayLai);
        }

        DatLichPageViewModel model = await _lichHenService.BuildDatLichPageAsync(maDichVu, maBacSi, tuanBatDau, ngay);

        if (laGoiNgam && model.ErrorMessage == null)
        {
            return PartialView("chonLich", model);
        }

        return View("datLich", model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanDatLich(DatLichRequest request)
    {
        string? error = null;
        int maLichHen = 0;

        if (!ModelState.IsValid)
        {
            error = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                ?? "Thông tin đặt lịch chưa hợp lệ.";
        }
        else if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int accountId))
        {
            return Challenge();
        }
        else
        {
            (error, maLichHen) = await _lichHenService.DatLichAsync(accountId, request);
        }

        if (error == null)
        {
            // Chuyển sang trang xác nhận kèm mã lịch hẹn vừa tạo (PRG: F5 không đặt lại)
            return RedirectToAction("DatLichThanhCong", new { id = maLichHen });
        }

        // Có lỗi: hiển thị lại trang, giữ nguyên bác sĩ, ngày và những gì người dùng đã nhập
        DatLichPageViewModel model = await _lichHenService.BuildDatLichPageAsync(
            request.MaDichVu, request.MaBacSi, request.TuanBatDau, request.Ngay);

        if (model.ErrorMessage == null)
        {
            model.MoTaTinhTrang = request.MoTaTinhTrang;
            model.FormError = error;
        }

        return View("datLich", model);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> datLichThanhCong(int id)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int accountId))
        {
            return Challenge();
        }

        DatLichThanhCongViewModel? model = await _lichHenService.LayThongTinDatLichThanhCongAsync(id, accountId);

        // Không có lịch hẹn, hoặc lịch hẹn của người khác: cùng một kết quả, không tiết lộ lịch hẹn có tồn tại hay không
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }
}