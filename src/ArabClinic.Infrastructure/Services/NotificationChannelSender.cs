using System.Net.Http.Json;

using ArabClinic.Application.Accounts;
using ArabClinic.Application.Notifications;

using Microsoft.Extensions.Configuration;
namespace ArabClinic.Infrastructure.Services;
public sealed class NotificationChannelSender(IAccountMessageSender email, IHttpClientFactory clients, IConfiguration configuration) : INotificationChannelSender
{
    public async Task<string?> SendEmailAsync(string recipient, string subject, string message, CancellationToken cancellationToken = default) { await email.SendAsync(recipient, subject, $"<p>{System.Net.WebUtility.HtmlEncode(message)}</p>", cancellationToken); return null; }
    public async Task<string?> SendSmsAsync(string recipient, string message, CancellationToken cancellationToken = default)
    {
        var endpoint = configuration["Notifications:Sms:Endpoint"]; var token = configuration["Notifications:Sms:Token"];
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(token)) throw new InvalidOperationException("SMS delivery is not configured.");
        var client = clients.CreateClient("sms"); using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = JsonContent.Create(new { to = recipient, message }) }; request.Headers.Authorization = new("Bearer", token); using var response = await client.SendAsync(request, cancellationToken); response.EnsureSuccessStatusCode(); return response.Headers.TryGetValues("X-Message-Id", out var values) ? values.FirstOrDefault() : null;
    }
}