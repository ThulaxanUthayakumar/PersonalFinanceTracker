using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using PersonalFinanceTracker.Application.Abstractions;

namespace PersonalFinanceTracker.Infrastructure.Email;

public sealed class SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger, IHostEnvironment environment) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var host = configuration["Email:SmtpHost"];
        if (string.IsNullOrWhiteSpace(host))
        {
            if (!environment.IsDevelopment()) throw new InvalidOperationException("SMTP is not configured.");
            logger.LogInformation("Development email to {Recipient}. Subject: {Subject}. Body: {Body}", to, subject, htmlBody);
            return;
        }

        using var client = new SmtpClient(host, configuration.GetValue("Email:SmtpPort", 587))
        {
            EnableSsl = configuration.GetValue("Email:UseSsl", true),
            Credentials = new NetworkCredential(configuration["Email:Username"], configuration["Email:Password"])
        };
        using var message = new MailMessage(configuration["Email:FromAddress"] ?? "noreply@example.com", to, subject, htmlBody)
        {
            IsBodyHtml = true
        };
        await client.SendMailAsync(message, cancellationToken);
    }
}
