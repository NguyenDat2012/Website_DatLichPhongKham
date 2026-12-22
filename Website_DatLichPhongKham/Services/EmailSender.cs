using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;
using Website_DatLichPhongKham.Models;

namespace Website_DatLichPhongKham.Services;

public interface IEmailSender
{
    // Không ném exception: lỗi gửi trả về trong kết quả để nơi gọi ghi vào ThongBao.
    Task<(bool ThanhCong, string? Loi)> GuiAsync(string den, string tieuDe, string noiDungHtml);
}

public class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;

    public SmtpEmailSender(IOptions<SmtpOptions> options)
    {
        _options = options.Value;
    }

    public async Task<(bool ThanhCong, string? Loi)> GuiAsync(string den, string tieuDe, string noiDungHtml)
    {
        if (!_options.DaCauHinh)
        {
            return (false, "Chưa cấu hình SMTP.");
        }

        try
        {
            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                Timeout = 15000
            };
            if (!string.IsNullOrWhiteSpace(_options.User))
            {
                client.Credentials = new NetworkCredential(_options.User, _options.Password);
            }

            using var mail = new MailMessage
            {
                From = new MailAddress(_options.FromAddress, _options.FromName, Encoding.UTF8),
                Subject = tieuDe,
                SubjectEncoding = Encoding.UTF8,
                Body = noiDungHtml,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true
            };
            mail.To.Add(den);

            await client.SendMailAsync(mail);
            return (true, null);
        }
        catch (Exception ex)
        {
            string loi = ex.Message.Length > 255 ? ex.Message[..255] : ex.Message;
            return (false, loi);
        }
    }
}
