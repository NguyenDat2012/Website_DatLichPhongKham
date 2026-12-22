using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Website_DatLichPhongKham.Models;
using Website_DatLichPhongKham.Services;

namespace Website_DatLichPhongKham.Controllers
{
    public class AuthenticationController : Controller
    {
        private readonly AuthService _authService;

        public AuthenticationController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public IActionResult SignIn(string? returnUrl)
        {
            return View("signIn", new signInViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> signIn(signInViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("signIn", model);
            }

            KetQuaDangNhap ketQua = await _authService.DangNhapAsync(model.Email, model.MatKhau);
            if (!ketQua.ThanhCong || ketQua.Account == null)
            {
                ModelState.AddModelError(string.Empty, ketQua.ErrorMessage ?? "Email hoặc mật khẩu không đúng.");
                return View("signIn", model);
            }

            await signInLocalAsync(
                ketQua.Account.Id,
                ketQua.Account.BenhNhan?.HoTen ?? ketQua.Account.Email,
                ketQua.Account.Role,
                ketQua.Account.BenhNhan?.Id,
                model.GhiNho
            );

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectByRole(ketQua.Account.Role);
        }

        private async Task signInLocalAsync(
            int accountId,
            string userName,
            int roleId,
            int? customerId,
            bool rememberMe = false)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, accountId.ToString()),
                new Claim(ClaimTypes.Name, userName),
                new Claim(ClaimTypes.Role, roleId.ToString())
            };

            if (customerId.HasValue)
            {
                claims.Add(new Claim("MaBN", customerId.Value.ToString()));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(7) : null
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authProperties
            );
        }

        private IActionResult RedirectByRole(int roleId)
        {
            return roleId switch
            {
                1 => RedirectToAction("Index", "QuanTri"),
                2 => RedirectToAction("Index", "BacSi"),
                3 => RedirectToAction("Index", "Home"),
                _ => RedirectToAction("Index", "Home"),
            };
        }

        [HttpGet]
        public IActionResult signUp()
        {
            return View("signUp", new signUpViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> signUp(signUpViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("signUp", model);
            }

            KetQuaDangKy ketQua = await _authService.DangKyBenhNhanAsync(model);
            if (!ketQua.ThanhCong)
            {
                foreach (LoiTruongDuLieu err in ketQua.Errors)
                {
                    ModelState.AddModelError(err.Field, err.Message);
                }
                return View("signUp", model);
            }

            return View("signIn", new signInViewModel { Email = ketQua.EmailDaChuanHoa! });
        }

        public async Task<IActionResult> signOut()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }
    }
}