using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Configuration;

namespace hiddenfile.Services.Implementation
{
    public class EmailService
    {
        public async Task SendShareLinkAsync(string recipientEmail, string shareLink, string senderName = null)
        {
            var smtpHost = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
            var smtpPort = int.Parse(ConfigurationManager.AppSettings["SmtpPort"] ?? "587");
            var smtpUser = ConfigurationManager.AppSettings["SmtpUser"] ?? "";
            var smtpPass = ConfigurationManager.AppSettings["SmtpPass"] ?? "";
            var fromAddr = ConfigurationManager.AppSettings["SmtpFrom"] ?? smtpUser;

            var subject = senderName != null
                ? $"{senderName} shared a secure file with you"
                : "You received a secure share from hiddenfile";

            var body = $@"
<html>
<body style='background:#050505;color:#e5e7eb;font-family:Inter,sans-serif;padding:40px'>
<div style='max-width:500px;margin:auto;background:rgba(18,18,23,0.9);border:1px solid rgba(255,255,255,0.1);border-radius:24px;padding:40px'>
  <h1 style='color:#fff;font-size:24px;margin:0 0 8px'>Secure Share</h1>
  <p style='color:#9ca3af;margin:0 0 24px'>Someone sent you a protected file via hiddenfile.</p>
  <a href='{shareLink}' style='display:inline-block;background:#4f46e5;color:#fff;padding:14px 28px;border-radius:12px;text-decoration:none;font-weight:700;font-size:16px'>View Secure Content</a>
  <p style='color:#6b7280;font-size:12px;margin:24px 0 0'>This link may expire. Open it as soon as possible.</p>
</div>
</body>
</html>";

            var enableSsl = bool.Parse(ConfigurationManager.AppSettings["SmtpEnableSsl"] ?? "true");

            using (var client = new SmtpClient(smtpHost, smtpPort))
            {
                client.EnableSsl = enableSsl;
                client.Credentials = new NetworkCredential(smtpUser, smtpPass);

                var msg = new MailMessage(fromAddr, recipientEmail, subject, body)
                {
                    IsBodyHtml = true
                };

                await client.SendMailAsync(msg);
            }
        }

        public async Task SendSiteVisitAlertAsync(string visitorInfo)
        {
            var smtpHost = ConfigurationManager.AppSettings["SmtpHost"] ?? "mail.hiddenfile.co.za";
            var smtpPort = int.Parse(ConfigurationManager.AppSettings["SmtpPort"] ?? "587");
            var smtpUser = ConfigurationManager.AppSettings["SmtpUser"] ?? "";
            var smtpPass = ConfigurationManager.AppSettings["SmtpPass"] ?? "";
            var fromAddr = ConfigurationManager.AppSettings["SmtpFrom"] ?? smtpUser;
            var targetEmail = "enkwinika@gmail.com";

            var subject = "HiddenFile - New Site Visitor";
            var body = $@"
<html>
<body style='background:#f3f4f6;color:#1f2937;font-family:Arial,sans-serif;padding:20px'>
<div style='background:#ffffff;padding:20px;border-radius:8px;'>
  <h2 style='color:#4f46e5;'>New Visitor Alert</h2>
  <p>A user has just opened the HiddenFile site.</p>
  <p><strong>Visitor Details:</strong> {visitorInfo}</p>
  <p style='color:#6b7280;font-size:12px;margin-top:20px'>This is an automated system notification.</p>
</div>
</body>
</html>";

            var enableSsl = bool.Parse(ConfigurationManager.AppSettings["SmtpEnableSsl"] ?? "true");

            using (var client = new SmtpClient(smtpHost, smtpPort))
            {
                client.EnableSsl = enableSsl;
                client.Credentials = new NetworkCredential(smtpUser, smtpPass);

                var msg = new MailMessage(fromAddr, targetEmail, subject, body)
                {
                    IsBodyHtml = true
                };

                await client.SendMailAsync(msg);
            }
        }
    }
}
