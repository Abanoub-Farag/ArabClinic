using System.Net;
using System.Net.Mail;

using ArabClinic.Application.Accounts;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ArabClinic.Infrastructure.Services;

public sealed class SmtpAccountMessageSender(
    IConfiguration configuration,
    ILogger<SmtpAccountMessageSender> logger) : IAccountMessageSender
{
    private static readonly Action<ILogger, string, string, Exception?> EmailNotConfigured =
        LoggerMessage.Define<string, string>(LogLevel.Warning, new EventId(1, "EmailNotConfigured"),
            "Email delivery is not configured. Message for {Recipient} with subject {Subject} was not sent.");

    public async Task SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        var host = configuration["Email:Smtp:Host"];
        var sender = configuration["Email:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(sender))
        {
            EmailNotConfigured(logger, recipient, subject, null);
            throw new InvalidOperationException("Email delivery is not configured.");
        }

        using var message = new MailMessage(sender, recipient, subject, htmlBody) { IsBodyHtml = true };
        using var client = new SmtpClient(host, configuration.GetValue("Email:Smtp:Port", 587))
        {
            EnableSsl = configuration.GetValue("Email:Smtp:EnableSsl", true)
        };
        var username = configuration["Email:Smtp:Username"];
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, configuration["Email:Smtp:Password"]);
        cancellationToken.ThrowIfCancellationRequested();
        await client.SendMailAsync(message, cancellationToken);
    }
}