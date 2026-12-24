using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;

namespace GameTournamentInfrastructure.Services.EmailServices
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendPasswordResetCodeAsync(string toEmail, string code, CancellationToken cancellationToken)
        {
            var host = _configuration["Email:Host"] ?? "smtp.gmail.com";
            var port = int.Parse(_configuration["Email:Port"] ?? "587");
            var enableSsl = bool.Parse(_configuration["Email:EnableSsl"] ?? "true");
            var from = _configuration["Email:From"] ?? "sabajafaricc@gmail.com";
            var displayName = _configuration["Email:DisplayName"] ?? "GameTournament";
            var password = _configuration["Email:Password"];

            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Email:Password تنظیم نشده است. برای جیمیل باید App Password با User Secrets یا appsettings.Development.json وارد شود.");
            }

            using var message = new MailMessage
            {
                From = new MailAddress(from, displayName),
                Subject = "کد تایید بازیابی رمز عبور",
                IsBodyHtml = true,
                Body = $@"
<div dir=""rtl"" style=""font-family: Tahoma, Arial, sans-serif; line-height: 1.8;"">
    <h2>بازیابی رمز عبور</h2>
    <p>سلام،</p>
    <p>برای تغییر رمز عبور حساب خود، کد تایید زیر را وارد کنید:</p>
    <p style=""font-size: 28px; font-weight: bold; letter-spacing: 6px; color: #1a56db;"">{code}</p>
    <p>این کد تا ۱۰ دقیقه معتبر است و تنها یک بار قابل استفاده می‌باشد.</p>
    <p>اگر این درخواست از سمت شما نبوده، این ایمیل را نادیده بگیرید.</p>
</div>"
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                Credentials = new NetworkCredential(from, password),
                Timeout = 30000
            };

            try
            {
                await client.SendMailAsync(message, cancellationToken);
            }
            catch (SmtpException ex)
            {
                _logger.LogError(ex, "ارسال ایمیل بازیابی رمز عبور به {Email} با شکست مواجه شد", toEmail);
                throw;
            }
        }
    }
}
