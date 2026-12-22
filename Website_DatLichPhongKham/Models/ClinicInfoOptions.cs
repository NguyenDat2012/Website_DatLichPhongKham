namespace Website_DatLichPhongKham.Models
{
    public class ClinicInfoOptions
    {
        public const string SectionName = "ClinicInfo";

        //Tên thương hiệu ở Header (ví dụ "NguyenDat")
        public string BrandName { get; set; } = string.Empty;

        //Dòng nhỏ dưới tên thương hiệu ở Header (ví dụ "Clinical")
        public string BrandSub { get; set; } = string.Empty;

        //Tên phòng khám ở Footer và dòng bản quyền.
        public string ClinicName { get; set; } = string.Empty;

        //Mô tả ngắn ở Footer
        public string Slogan { get; set; } = string.Empty;

        //Số hotline dùng cho liên kết tel: (ví dụ "19006868")
        public string Hotline { get; set; } = string.Empty;

        //Số hotline để hiển thị (ví dụ "1900 6868").
        public string HotlineDisplay { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        //Hotline đã lọc chỉ còn chữ số và dấu '+', an toàn để đặt vào href="tel:...".
        public string HotlineDialNumber =>
            new string(Hotline.Where(c => char.IsDigit(c) || c == '+').ToArray());

        //Chuỗi hotline hiển thị cho người dùng.
        public string HotlineText =>
            string.IsNullOrWhiteSpace(HotlineDisplay) ? Hotline : HotlineDisplay;

        //Có hotline hợp lệ hay không (nếu không, Header/Footer ẩn mục hotline thay vì tạo link tel: rỗng).
        public bool HasHotline => HotlineDialNumber.Length > 0;
    }
}
