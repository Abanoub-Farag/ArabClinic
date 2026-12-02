using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;

using ArabClinic.Application.Invoices;

using Microsoft.Extensions.Configuration;
namespace ArabClinic.Infrastructure.Services;
public sealed class HttpOnlinePaymentGateway(IHttpClientFactory clients, IConfiguration configuration) : IOnlinePaymentGateway
{
    private string? Endpoint => configuration["Payments:Endpoint"]; private string? ApiKey => configuration["Payments:ApiKey"]; private string? WebhookSecret => configuration["Payments:WebhookSecret"];
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Endpoint) && !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(WebhookSecret);
    public async Task<OnlineCheckoutResult> CreateCheckoutAsync(OnlineCheckoutRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured) return new(false, null, null, "Online payments are not configured."); var client = clients.CreateClient("payments"); using var message = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = JsonContent.Create(new { invoiceId = request.InvoiceId, amount = request.Amount, currency = request.Currency, returnUrl = request.ReturnUrl, webhookUrl = request.WebhookUrl }) }; message.Headers.Authorization = new("Bearer", ApiKey); using var response = await client.SendAsync(message, cancellationToken); if (!response.IsSuccessStatusCode) return new(false, null, null, $"Payment provider returned {(int)response.StatusCode}."); var result = await response.Content.ReadFromJsonAsync<GatewayResponse>(cancellationToken); return result?.CheckoutUrl is null ? new(false, null, null, "Payment provider returned an invalid response.") : new(true, result.CheckoutUrl, result.Reference, null);
    }
    public bool VerifyWebhook(string payload, string signature) { if (string.IsNullOrWhiteSpace(WebhookSecret) || string.IsNullOrWhiteSpace(signature)) return false; using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(WebhookSecret)); var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))); return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(signature.ToUpperInvariant())); }
    private sealed record GatewayResponse(string CheckoutUrl, string? Reference);
}