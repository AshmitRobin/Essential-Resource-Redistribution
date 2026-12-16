using System.Net;
using System.Net.Mail;
using ERR.Models;
using Microsoft.Extensions.Options;

namespace ERR.Services;

public class SmtpSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string User { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "";
}

public class EmailService(IOptions<SmtpSettings> options, ILogger<EmailService> log, IHostEnvironment env)
{
    public async Task SendOtpAsync(string to, string name, string code, string purpose)
    {
        var s = options.Value;
        if (string.IsNullOrWhiteSpace(s.Host))
        {
            if (env.IsDevelopment()) log.LogWarning("SMTP not configured. Code for {Email}: {Code}", to, code);
            else log.LogError("SMTP not configured. Could not email {Email}", to);
            return;
        }

        var heading = purpose == OtpPurpose.Reset ? "Reset your password" : "Verify your email";
        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:480px;margin:auto;padding:28px;background:#fff8ee;border-radius:18px;color:#3a1840">
              <p style="letter-spacing:6px;font-weight:800;margin:0 0 18px">ERR</p>
              <h2 style="margin:0 0 8px">{heading}</h2>
              <p>Hi {WebUtility.HtmlEncode(name)}, use this code to continue:</p>
              <p style="font-size:34px;font-weight:800;letter-spacing:10px;margin:18px 0">{code}</p>
              <p style="color:#6b5a78;font-size:13px">It expires in {OtpService.Expiry} minutes. If you did not ask for it, you can ignore this email.</p>
            </div>
            """;

        using var msg = new MailMessage(new MailAddress(string.IsNullOrWhiteSpace(s.From) ? s.User : s.From, "ERR"), new MailAddress(to))
        {
            Subject = $"{code} is your ERR code",
            Body = html,
            IsBodyHtml = true
        };
        using var smtp = new SmtpClient(s.Host, s.Port) { EnableSsl = true, Credentials = new NetworkCredential(s.User, s.Password) };
        await smtp.SendMailAsync(msg);
    }
}
