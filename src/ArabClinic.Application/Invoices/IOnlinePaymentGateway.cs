namespace ArabClinic.Application.Invoices;
public sealed record OnlineCheckoutRequest(int InvoiceId, decimal Amount, string Currency, string ReturnUrl, string WebhookUrl);
public sealed record OnlineCheckoutResult(bool Success, string? CheckoutUrl, string? ProviderReference, string? Error);
public interface IOnlinePaymentGateway
{
    bool IsConfigured { get; }
    Task<OnlineCheckoutResult> CreateCheckoutAsync(OnlineCheckoutRequest request, CancellationToken cancellationToken = default);
    bool VerifyWebhook(string payload, string signature);
}