using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Website_DatLichPhongKham.Models;
using Website_DatLichPhongKham.Services;

namespace Website_DatLichPhongKham.Controllers;

[Authorize(Roles = "2")]
public class BacSiController : Controller
{
    private readonly BacSiService _bacSiService;

    public BacSiController(BacSiService bacSiService)
    {
        _bacSiService = bacSiService;
    }

    // Không nhận mã bác sĩ từ request: bác sĩ luôn được xác định từ tài khoản đăng nhập.
    [HttpGet]
    public async Task<IActionResult> Index(string? ngay, string? trangThai, string? q, int trang = 1)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTaiKhoan))
        {
            return Challenge();
        }

        BacSiViewModel model = await _bacSiService.LayTrangAsync(maTaiKhoan, ngay, trangThai, q, trang);
        return View("Index", model);
    }

    [HttpGet]
    public async Task<IActionResult> quanLyCaLamViec(DateOnly? ngay)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTaiKhoan))
        {
            return Challenge();
        }

        BacSiQuanLyCaLamViecViewModel model = await _bacSiService.LayCaLamViecAsync(maTaiKhoan, ngay);
        return View("quanLyCaLamViec", model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatDaKham(int maLichHen, string? ngay, string? trangThai, string? q, int trang = 1)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTaiKhoan))
        {
            return Challenge();
        }

        KetQuaCapNhatDaKham ketQua = await _bacSiService.CapNhatDaKhamAsync(maTaiKhoan, maLichHen);
        if (ketQua.ThanhCong)
        {
            TempData["ThongBaoThanhCong"] = ketQua.Message;
        }
        else
        {
            TempData["ThongBaoLoi"] = ketQua.Message;
        }

        return RedirectToAction(nameof(Index), new { ngay, trangThai, q, trang });
    }

    // Bác sĩ gửi đơn báo bận. Chưa khóa khung nào: quản trị viên duyệt rồi mới xử lý.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoDonBaoBan([FromForm] BacSiTaoDonBaoBanInput input)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTaiKhoan))
        {
            return Challenge();
        }

        BacSiKetQuaDonBaoBan ketQua = await _bacSiService.TaoDonBaoBanAsync(maTaiKhoan, input);
        TempData[ketQua.ThanhCong ? "ThongBaoThanhCong" : "ThongBaoLoi"] = ketQua.Message;

        return RedirectToAction(nameof(quanLyCaLamViec), new { ngay = input.Ngay?.ToString("yyyy-MM-dd") });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyDonBaoBan(int maDon, DateOnly? ngay)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int maTaiKhoan))
        {
            return Challenge();
        }

        BacSiKetQuaDonBaoBan ketQua = await _bacSiService.HuyDonBaoBanAsync(maTaiKhoan, maDon);
        TempData[ketQua.ThanhCong ? "ThongBaoThanhCong" : "ThongBaoLoi"] = ketQua.Message;

        return RedirectToAction(nameof(quanLyCaLamViec), new { ngay = ngay?.ToString("yyyy-MM-dd") });
    }


}
