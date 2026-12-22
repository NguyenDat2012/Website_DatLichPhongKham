using System.ComponentModel.DataAnnotations;

namespace Website_DatLichPhongKham.Models
{
    public class signUpViewModel
    {

        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [StringLength(255, ErrorMessage = "Email tối đa 255 ký tự.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = null!;

        [Display(Name = "Số điện thoại")]
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [RegularExpression(@"^0[0-9]{9}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng số 0.")]
        public string SoDienThoai { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 đến 100 ký tự.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
        [StringLength(50, ErrorMessage = "Họ tên tối đa 50 ký tự.")]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập ngày sinh.")]
        [Display(Name = "Ngày sinh")]
        public DateOnly? NgaySinh { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn giới tính.")]
        [StringLength(10, ErrorMessage = "Giới tính tối đa 10 ký tự.")]
        [Display(Name = "Giới tính")]
        public string GioiTinh { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
        [Display(Name = "Địa chỉ")]
        public string DiaChi { get; set; } = null!;

    }
}
