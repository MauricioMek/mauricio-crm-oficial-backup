using System.Net;
using System.Net.Mail;
using M2K.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace M2K.Infrastructure.Identity;

public sealed class AdminPasswordOtpSender(
    IHostEnvironment environment,
    IConfiguration configuration,
    ILogger<AdminPasswordOtpSender> logger) : IAdminPasswordOtpSender
{
    public async Task SendAsync(string email, string code, CancellationToken cancellationToken)
    {
        if (environment.IsDevelopment())
        {
            // Explicit development-only fallback; never emit an OTP in production logs.
            logger.LogWarning("DEV ONLY — Admin password verification code for {Email}: {Code}", email, code);
            return;
        }

        var smtp = configuration.GetSection("AdminSecurity:Smtp");
        var host = smtp["Host"];
        var from = smtp["FromAddress"];
        var user = smtp["Username"];
        var password = smtp["Password"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from) ||
            string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password) ||
            !int.TryParse(smtp["Port"], out var port) || port is < 1 or > 65535 ||
            !bool.TryParse(smtp["EnableSsl"], out var enableSsl) || !enableSsl)
        {
            throw new InvalidOperationException("AdminSecurity:Smtp requires Host, FromAddress, Username, Password, Port and EnableSsl=true in production.");
        }

        using var message = new MailMessage(from, email)
        {
            Subject = "M2K Matrix — código para alterar a senha administrativa",
            Body = $"Seu código de verificação é {code}. Ele expira em 10 minutos. Se você não solicitou esta alteração, ignore esta mensagem."
        };
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(user, password)
        };
        await client.SendMailAsync(message, cancellationToken);
    }
}
