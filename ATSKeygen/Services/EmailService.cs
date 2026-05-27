using System.Net;
using System.Net.Mail;

namespace ATSKeygen.Services
{
    public class EmailService
    {
        private readonly SmtpSettingsService _smtpSettingsService;

        public EmailService(SmtpSettingsService smtpSettingsService)
        {
            _smtpSettingsService = smtpSettingsService;
        }

        public async Task SendLicenseAsync(string toEmail, string clientName,
            string productName, string licenseKey, string expiryDate)
        {
            var s = _smtpSettingsService.Settings;

            if (string.IsNullOrWhiteSpace(s.Host))
                throw new InvalidOperationException("SMTP is not configured. Go to Settings → Email Delivery.");

#pragma warning disable SYSLIB0006
            using var client = new SmtpClient(s.Host, s.Port)
            {
                EnableSsl = s.UseSsl,
                Credentials = new NetworkCredential(s.User, s.Password)
            };
#pragma warning restore SYSLIB0006

            var body = $"Dear {clientName},\n\n" +
                       $"Your license key for {productName}:\n\n" +
                       $"{licenseKey}\n\n" +
                       $"Expiry Date: {expiryDate}\n\n" +
                       $"Keep this key secure and do not share it.\n\n" +
                       $"Best regards,\n{s.FromName}";

            using var message = new MailMessage
            {
                From = new MailAddress(s.FromAddress, s.FromName),
                Subject = $"Your License Key — {productName}",
                Body = body
            };
            message.To.Add(new MailAddress(toEmail, clientName));

            await client.SendMailAsync(message);
        }

        public async Task SendTestAsync()
        {
            var s = _smtpSettingsService.Settings;

            if (string.IsNullOrWhiteSpace(s.Host))
                throw new InvalidOperationException("SMTP host is not configured.");

#pragma warning disable SYSLIB0006
            using var client = new SmtpClient(s.Host, s.Port)
            {
                EnableSsl = s.UseSsl,
                Credentials = new NetworkCredential(s.User, s.Password)
            };
#pragma warning restore SYSLIB0006

            using var message = new MailMessage
            {
                From = new MailAddress(s.FromAddress, s.FromName),
                Subject = "ATS Keygen — SMTP Test",
                Body = "SMTP connection test successful."
            };
            message.To.Add(s.FromAddress);

            await client.SendMailAsync(message);
        }
    }
}
