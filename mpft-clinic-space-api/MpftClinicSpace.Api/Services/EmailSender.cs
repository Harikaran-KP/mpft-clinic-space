using System.Net;
using System.Net.Mail;

namespace MpftClinicSpace.Api.Services;

public class EmailSender(IConfiguration config, IHostEnvironment environment) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        // 1. Always save a copy, so an email can be shown without a mail server.
        await SaveCopyAsync(to, subject, htmlBody);

        // 2. Only if SMTP is configured, send it for real.
        var host = config["Email:Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
            return;

        var user = config["Email:Smtp:User"];
        var from = config["Email:Smtp:From"] ?? user ?? "no-reply@example.nhs.uk";

        using var client = new SmtpClient(host, config.GetValue("Email:Smtp:Port", 587))
        {
            EnableSsl = config.GetValue("Email:Smtp:EnableSsl", true),
            Credentials = string.IsNullOrWhiteSpace(user)
                ? null
                : new NetworkCredential(user, config["Email:Smtp:Password"])
        };
        await client.SendMailAsync(new MailMessage(from, to, subject, htmlBody) { IsBodyHtml = true });
    }

    private async Task SaveCopyAsync(string to, string subject, string htmlBody)
    {
        var folder = Path.Combine(environment.ContentRootPath, "sent-emails");
        Directory.CreateDirectory(folder);

        var safeTo = string.Concat(to.Where(c => char.IsLetterOrDigit(c) || c is '.' or '@' or '-'));
        var path = Path.Combine(folder, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{safeTo}.html");

        var html = $"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><title>{WebUtility.HtmlEncode(subject)}</title></head>
            <body style="font-family: Arial, sans-serif; max-width: 640px; margin: 2rem auto;">
            <p style="max-width: 600px; margin: 0 auto; padding-bottom: 12px; border-bottom: 1px solid #d8dde0; font-size: 14px;">
            <strong>To:</strong> {WebUtility.HtmlEncode(to)}<br>
            <strong>Subject:</strong> {WebUtility.HtmlEncode(subject)}<br>
            <strong>Date:</strong> {DateTime.UtcNow:u}</p>
            <br>
            {htmlBody}
            </body>
            </html>
            """;

        await File.WriteAllTextAsync(path, html);
    }
}
