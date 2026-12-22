using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Website_DatLichPhongKham.Models;
using Website_DatLichPhongKham.Services;

namespace Website_DatLichPhongKham.Controllers;

[Authorize(Roles = "3")]
public class BenhNhanController : Controller
{
    private const string ClaimMaBenhNhan = "MaBN";

    private readonly BenhNhanService _benhNhanService;

    public BenhNhanController(BenhNhanService benhNhanService)
    {
        _benhNhanService = benhNhanService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? doiLich, int? maBacSiMoi, string? ngayDoi)
    {
        if (!TryGetIds(out int accountId, out int maBenhNhan))
        {
            return Forbid();
        }

        BenhNhanIndexViewModel? model = await _benhNhanService.BuildPageIndexAsync(
            accountId, maBenhNhan, doiLich, maBacSiMoi, ngayDoi);

        if (model == null)
        {
            return Forbid();
        }

        // Thông báo thuộc MVC nên được lấy từ TempData tại Controller.
        GanThongBao(model);
        ViewData["Title"] = "Hồ sơ & Lịch hẹn";

        // Điền sẵn form "Sửa hồ sơ" bằng dữ liệu hiện tại.
        ThongTinBenhNhanViewModel tt = model.ThongTin;
        model.FormSua = new CapNhatThongTinRequest
        {
            HoTen = tt.HoTen,
            NgaySinh = tt.NgaySinh,
            GioiTinh = tt.GioiTinh,
            DiaChi = tt.DiaChi,
            Email = tt.Email,
            SoDienThoai = tt.SoDienThoai
        };

        return View(model);
    }

    // Cập nhật hồ sơ
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatThongTin(
        [Bind(Prefix = nameof(BenhNhanIndexViewModel.FormSua))] CapNhatThongTinRequest request)
    {
        if (!TryGetIds(out int accountId, out int maBenhNhan))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return await TraLaiFormSua(request, accountId, maBenhNhan);
        }

        string hoTen = request.HoTen.Trim();
        string gioiTinh = request.GioiTinh.Trim();
        string diaChi = request.DiaChi.Trim();
        string email = request.Email.Trim();
        string soDienThoai = request.SoDienThoai.Trim();

        if (request.NgaySinh!.Value > ClinicTime.TodayVn())
        {
            ModelState.AddModelError(KhoaForm(nameof(request.NgaySinh)), "Ngày sinh không hợp lệ.");
        }

        if (await _benhNhanService.EmailDaDuocSuDungAsync(accountId, email))
        {
            ModelState.AddModelError(KhoaForm(nameof(request.Email)), "Email này đã được sử dụng.");
        }

        if (await _benhNhanService.SoDienThoaiDaDuocSuDungAsync(accountId, soDienThoai))
        {
            ModelState.AddModelError(KhoaForm(nameof(request.SoDienThoai)), "Số điện thoại này đã được sử dụng.");
        }

        if (!ModelState.IsValid)
        {
            return await TraLaiFormSua(request, accountId, maBenhNhan);
        }

        // Service chịu trách nhiệm lấy entity, cập nhật và lưu xuống CSDL.
        KetQuaCapNhatHoSo ketQua = await _benhNhanService.CapNhatThongTinAsync(
            accountId,
            maBenhNhan,
            hoTen,
            request.NgaySinh.Value,
            gioiTinh,
            diaChi,
            email,
            soDienThoai);

        if (ketQua == KetQuaCapNhatHoSo.KhongTimThayBenhNhan)
        {
            return BaoLoi("Không tìm thấy hồ sơ bệnh nhân.");
        }

        if (ketQua == KetQuaCapNhatHoSo.XungDotDuLieu)
        {
            // Có thể xảy ra khi hai người cùng cập nhật một email/SĐT gần như đồng thời.
            ModelState.AddModelError(string.Empty,
                "Không lưu được thông tin. Email hoặc số điện thoại có thể đã được sử dụng.");
            return await TraLaiFormSua(request, accountId, maBenhNhan);
        }

        await CapNhatClaimTen(hoTen);
        return BaoThanhCong("Đã cập nhật thông tin cá nhân.");
    }

    private static string KhoaForm(string tenTruong) =>
        $"{nameof(BenhNhanIndexViewModel.FormSua)}.{tenTruong}";

    // Vẽ lại trang Index với form sửa hồ sơ đang mở, giữ nguyên dữ liệu đã nhập.
    private async Task<IActionResult> TraLaiFormSua(
        CapNhatThongTinRequest request,
        int accountId,
        int maBenhNhan)
    {
        BenhNhanIndexViewModel? model = await _benhNhanService.BuildPageIndexAsync(
            accountId, maBenhNhan, null, null, null);

        if (model == null)
        {
            return Forbid();
        }

        GanThongBao(model);
        ViewData["Title"] = "Hồ sơ & Lịch hẹn";
        model.FormSua = request;
        model.MoModalSua = true;

        return View(nameof(Index), model);
    }

    // ---------- Hủy lịch ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyLichHen(HuyLichHenRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BaoLoi(LoiDauTien());
        }

        if (!TryGetIds(out int accountId, out int maBenhNhan))
        {
            return Forbid();
        }

        string? loi = await _benhNhanService.HuyLichHenAsync(
            request.MaLichHen, accountId, maBenhNhan, request.LyDoHuy);

        if (loi != null)
        {
            return BaoLoi(loi);
        }

        return BaoThanhCong($"Lịch hẹn #{request.MaLichHen} đã được hủy.");
    }

    // ---------- Đổi lịch ----------

    // Đổi lịch = tạo lịch hẹn mới (cùng dịch vụ, có thể giữ hoặc đổi bác sĩ), lịch cũ chuyển DaHuy và trỏ MaLichHenMoi sang lịch mới.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiLichHen(DoiLichHenRequest request)
    {
        if (!TryGetIds(out int accountId, out int maBenhNhan))
        {
            return Forbid();
        }

        // Lỗi thì quay lại trang với phần đổi lịch đang mở, giữ bác sĩ và ngày đã chọn.
        IActionResult Loi(string thongBao) =>
            BaoLoi(thongBao, request.MaLichHen, request.MaBacSiMoi, request.NgayDoi);

        if (request.MaKhungGioMoi <= 0)
        {
            return Loi("Vui lòng chọn khung giờ mới.");
        }

        KetQuaDoiLichHen ketQua = await _benhNhanService.DoiLichHenAsync(
            request.MaLichHen,
            request.MaKhungGioMoi,
            accountId,
            maBenhNhan);

        if (!ketQua.ThanhCong)
        {
            // Lịch không tồn tại/không thuộc người đăng nhập thì không mở lại panel đổi lịch.
            if (ketQua.KhongTimThayLichHen)
            {
                return BaoLoi(ketQua.Loi!);
            }

            return Loi(ketQua.Loi!);
        }

        return BaoThanhCong(
            $"Đã đổi lịch hẹn thành công. Mã lịch hẹn mới: #{ketQua.MaLichHenMoi}.");
    }

    // ---------- Helper của Controller ----------

    // ID bệnh nhân luôn lấy từ claim đăng nhập, không nhận từ query/form.
    private bool TryGetIds(out int accountId, out int maBenhNhan)
    {
        maBenhNhan = 0;
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out accountId)
               && int.TryParse(User.FindFirstValue(ClaimMaBenhNhan), out maBenhNhan);
    }

    private void GanThongBao(BenhNhanIndexViewModel model)
    {
        model.ThongBao = TempData["ThongBaoThanhCong"] as string;
        model.ThongBaoLoi = TempData["ThongBaoLoi"] as string ?? model.ThongBaoLoi;
    }

    // Header lấy tên từ claim Name: đổi tên xong phải ghi lại cookie.
    private async Task CapNhatClaimTen(string hoTen)
    {
        List<Claim> claims = User.Claims
            .Where(c => c.Type != ClaimTypes.Name)
            .ToList();
        claims.Add(new Claim(ClaimTypes.Name, hoTen));

        ClaimsIdentity identity = new(
            claims, CookieAuthenticationDefaults.AuthenticationScheme);

        AuthenticateResult auth = await HttpContext.AuthenticateAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            auth.Properties ?? new AuthenticationProperties());
    }

    private string LoiDauTien()
    {
        return ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
            ?? "Dữ liệu chưa hợp lệ.";
    }

    // Thông báo đi qua TempData rồi chuyển về Index (Post/Redirect/Get: F5 không gửi lại form).
    private IActionResult BaoThanhCong(string thongBao)
    {
        TempData["ThongBaoThanhCong"] = thongBao;
        return RedirectToAction(nameof(Index));
    }

    private IActionResult BaoLoi(string thongBao, int? doiLich = null, int? maBacSiMoi = null, string? ngayDoi = null)
    {
        TempData["ThongBaoLoi"] = thongBao;
        return RedirectToAction(nameof(Index), new { doiLich, maBacSiMoi, ngayDoi });
    }
}