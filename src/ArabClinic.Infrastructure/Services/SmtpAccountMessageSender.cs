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

    private static readonly Action<ILogger, string, Exception?> EmailFailed =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(2, "SmtpEmailFailed"),
            "SMTP email delivery failed for {Recipient}.");

    public async Task SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        var host = configuration["Email:Smtp:Host"];
        var sender = configuration["Email:From"];
        var username = configuration["Email:Smtp:Username"];
        var password = configuration["Email:Smtp:Password"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(sender) ||
            string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            EmailNotConfigured(logger, recipient, subject, null);
            throw new InvalidOperationException("Email delivery is not configured.");
        }

        var senderName = configuration["Email:FromName"]?.Trim() ?? "ArabClinic";
        using var message = new MailMessage
        {
            From = new MailAddress(sender, senderName),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true
        };
        message.To.Add(recipient);
        using var client = new SmtpClient(host, configuration.GetValue("Email:Smtp:Port", 587))
        {
            EnableSsl = configuration.GetValue("Email:Smtp:EnableSsl", true),
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(username, password)
        };
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is SmtpException or InvalidOperationException)
        {
            EmailFailed(logger, recipient, exception);
            throw new InvalidOperationException("SMTP email delivery failed.", exception);
        }
    }
}