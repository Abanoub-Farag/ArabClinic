namespace ArabClinic.Application.Notifications;
public interface INotificationChannelSender
{
    Task<string?> SendEmailAsync(string recipient, string subject, string message, CancellationToken cancellationToken = default);
    Task<string?> SendSmsAsync(string recipient, string message, CancellationToken cancellationToken = default);
}