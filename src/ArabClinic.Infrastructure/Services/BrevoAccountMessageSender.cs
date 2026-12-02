using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArabClinic.Application.Accounts;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ArabClinic.Infrastructure.Services;

public sealed class BrevoAccountMessageSender(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<BrevoAccountMessageSender> logger) : IAccountMessageSender
{
    private static readonly Action<ILogger, string, Exception?> EmailNotConfigured =
        LoggerMessage.Define<string>(LogLevel.Warning, new EventId(1, "BrevoNotConfigured"),
            "Brevo email delivery is not configured. Message for {Recipient} was not sent.");

    private static readonly Action<ILogger, string, string?, Exception?> EmailSent =
        LoggerMessage.Define<string, string?>(LogLevel.Information, new EventId(2, "BrevoEmailSent"),
            "Brevo accepted an email for {Recipient}. Message id: {MessageId}.");

    private static readonly Action<ILogger, string, int, Exception?> EmailFailed =
        LoggerMessage.Define<string, int>(LogLevel.Error, new EventId(3, "BrevoEmailFailed"),
            "Brevo rejected an email for {Recipient} with HTTP status {StatusCode}.");

    private static readonly Action<ILogger, string, Exception?> EmailTransportFailed =
        LoggerMessage.Define<string>(LogLevel.Error, new EventId(4, "BrevoTransportFailed"),
            "Brevo email delivery failed for {Recipient}.");

    public async Task SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        var apiKey = configuration["Email:Brevo:ApiKey"]?.Trim();
        var senderEmail = configuration["Email:From"]?.Trim();
        var senderName = configuration["Email:FromName"]?.Trim() ?? "ArabClinic";

        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(senderEmail))
        {
            EmailNotConfigured(logger, recipient, null);
            throw new InvalidOperationException("Brevo email delivery is not configured.");
        }

        if (apiKey.Any(char.IsControl))
        {
            EmailNotConfigured(logger, recipient, null);
            throw new InvalidOperationException("The configured Brevo API key contains invalid characters.");
        }

        var payload = new BrevoEmailRequest(
            new BrevoContact(senderName, senderEmail),
            [new BrevoContact(null, recipient)],
            subject,
            htmlBody);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "smtp/email")
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.Add("api-key", apiKey);
            request.Headers.Accept.ParseAdd("application/json");

            var client = httpClientFactory.CreateClient("brevo");
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                EmailFailed(logger, recipient, (int)response.StatusCode, null);
                var error = await ReadErrorAsync(response, cancellationToken);
                var providerDetail = string.IsNullOrWhiteSpace(error?.Message)
                    ? string.Empty
                    : $" Brevo: {error.Message}";
                throw new InvalidOperationException(
                    $"Brevo email delivery failed with HTTP status {(int)response.StatusCode}.{providerDetail}");
            }

            var result = await response.Content.ReadFromJsonAsync<BrevoEmailResponse>(cancellationToken);
            EmailSent(logger, recipient, result?.MessageId, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            EmailTransportFailed(logger, recipient, exception);
            throw new InvalidOperationException("Brevo email delivery is temporarily unavailable.", exception);
        }
    }

    private sealed record BrevoEmailRequest(
        BrevoContact Sender,
        IReadOnlyList<BrevoContact> To,
        string Subject,
        string HtmlContent);

    private sealed record BrevoContact(string? Name, string Email);

    private sealed record BrevoEmailResponse([property: JsonPropertyName("messageId")] string? MessageId);

    private sealed record BrevoErrorResponse(
        [property: JsonPropertyName("code")] string? Code,
        [property: JsonPropertyName("message")] string? Message);

    private static async Task<BrevoErrorResponse?> ReadErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(content)) return null;
        try
        {
            return JsonSerializer.Deserialize<BrevoErrorResponse>(content);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
