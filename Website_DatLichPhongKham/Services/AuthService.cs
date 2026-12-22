using Microsoft.EntityFrameworkCore;
using Website_DatLichPhongKham.Data;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Services
{
    public sealed record KetQuaDangNhap(bool ThanhCong, Account? Account, string? ErrorMessage);

    public sealed record LoiTruongDuLieu(string Field, string Message);

    public sealed record KetQuaDangKy(
        bool ThanhCong,
        string? EmailDaChuanHoa,
        List<LoiTruongDuLieu> Errors);

    public class AuthService
    {
        private readonly QlDatLichPhongKhamContext _context;

        public AuthService(QlDatLichPhongKhamContext context)
        {
            _context = context;
        }

        public async Task<KetQuaDangNhap> DangNhapAsync(string email, string matKhau)
        {
            Account? account = await _context.Accounts
                .AsNoTracking()
                .Include(a => a.BenhNhan)
                .FirstOrDefaultAsync(a => a.Email == email);

            try
            {
                if (account != null && BCrypt.Net.BCrypt.Verify(matKhau, account.MatKhau))
                {
                    return new KetQuaDangNhap(true, account, null);
                }

                return new KetQuaDangNhap(false, null, "Email hoặc mật khẩu không đúng.");
            }
            catch
            {
                return new KetQuaDangNhap(false, null, "Đã xảy ra lỗi. Vui lòng thử lại.");
            }
        }

        public async Task<KetQuaDangKy> DangKyBenhNhanAsync(signUpViewModel model)
        {
            string email = model.Email.Trim();
            string soDienThoai = model.SoDienThoai.Trim();
            string hoTen = model.HoTen.Trim();
            string gioiTinh = model.GioiTinh.Trim();
            string diaChi = model.DiaChi.Trim();

            if (model.NgaySinh!.Value > ClinicTime.TodayVn())
            {
                return new KetQuaDangKy(
                    false,
                    null,
                    new List<LoiTruongDuLieu>
                    {
                        new(nameof(model.NgaySinh), "Ngày sinh không hợp lệ.")
                    });
            }

            Account? account = await _context.Accounts
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Email == email || a.SoDienThoai == soDienThoai);

            if (account != null)
            {
                List<LoiTruongDuLieu> errors = new();
                if (account.Email == email)
                {
                    errors.Add(new(nameof(model.Email), "Email đã tồn tại."));
                }
                if (account.SoDienThoai == soDienThoai)
                {
                    errors.Add(new(nameof(model.SoDienThoai), "SĐT đã tồn tại."));
                }
                return new KetQuaDangKy(false, null, errors);
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                Account newAccount = new Account
                {
                    Email = email,
                    SoDienThoai = soDienThoai,
                    MatKhau = BCrypt.Net.BCrypt.HashPassword(model.MatKhau),
                    TrangThai = true,
                    NgayTao = ClinicTime.NowVn(),
                    Role = 3
                };
                _context.Accounts.Add(newAccount);
                await _context.SaveChangesAsync();

                BenhNhan newBenhNhan = new BenhNhan
                {
                    MaTaiKhoan = newAccount.Id,
                    HoTen = hoTen,
                    NgaySinh = model.NgaySinh.Value,
                    GioiTinh = gioiTinh,
                    DiaChi = diaChi
                };
                _context.BenhNhans.Add(newBenhNhan);
                await _context.SaveChangesAsync();

                await tx.CommitAsync();
                return new KetQuaDangKy(true, email, new List<LoiTruongDuLieu>());
            }
            catch
            {
                await tx.RollbackAsync();
                _context.ChangeTracker.Clear();
                return new KetQuaDangKy(
                    false,
                    null,
                    new List<LoiTruongDuLieu>
                    {
                        new(string.Empty, "Đã xảy ra lỗi. Vui lòng thử lại.")
                    });
            }
        }
    }
}