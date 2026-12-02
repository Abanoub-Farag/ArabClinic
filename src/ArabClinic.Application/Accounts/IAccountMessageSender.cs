namespace ArabClinic.Application.Accounts;

public interface IAccountMessageSender
{
    Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken = default);
}