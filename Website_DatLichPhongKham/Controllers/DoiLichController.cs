using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Website_DatLichPhongKham.Models;
using Website_DatLichPhongKham.Services;

namespace Website_DatLichPhongKham.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DoiLichController : Controller
{
    private const string TempLoi = "DoiLichLoi";
    private const string TempKetQua = "DoiLichKetQua";

    private readonly DoiLichService _doiLich;

    public DoiLichController(DoiLichService doiLich)
    {
        _doiLich = doiLich;
    }

    [HttpGet]
    public async Task<IActionResult> ChonDeXuat(string? token)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";

        DoiLichPageViewModel model = await _doiLich.LayTrangAsync(token);
        model.ThongBaoLoi = TempData[TempLoi] as string;
        return View("chonDeXuat", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhan(string? token, int maDeXuat)
    {
        KetQuaDoiLich ketQua = await _doiLich.ChonDeXuatAsync(token, maDeXuat);
        return XuLyKetQua(ketQua, token);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyLich(string? token)
    {
        KetQuaDoiLich ketQua = await _doiLich.HuyLichAsync(token);
        return XuLyKetQua(ketQua, token);
    }

    [HttpGet]
    public IActionResult ThanhCong()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";

        string? json = TempData[TempKetQua] as string;
        if (string.IsNullOrEmpty(json))
        {
            return RedirectToAction("Index", "Home");
        }

        KetQuaDoiLich? ketQua = JsonSerializer.Deserialize<KetQuaDoiLich>(json);
        return ketQua == null ? RedirectToAction("Index", "Home") : View("doiLichThanhCong", ketQua);
    }

    // Thành công: sang trang kết quả (PRG, F5 không gửi lại). Lỗi: quay về trang chọn, trang tự tải lại tình trạng khung giờ.
    private IActionResult XuLyKetQua(KetQuaDoiLich ketQua, string? token)
    {
        if (ketQua.ThanhCong)
        {
            TempData[TempKetQua] = JsonSerializer.Serialize(ketQua);
            return RedirectToAction(nameof(ThanhCong));
        }

        TempData[TempLoi] = ketQua.Message;
        return RedirectToAction(nameof(ChonDeXuat), new { token });
    }
}
