using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using ArabClinic.Application.Invoices;

namespace ArabClinic.Infrastructure.Services;

/// <summary>A development-only checkout simulator. It never contacts an external provider.</summary>
public sealed class MockOnlinePaymentGateway : IOnlinePaymentGateway
{
    public bool IsConfigured => true;

    public Task<OnlineCheckoutResult> CreateCheckoutAsync(
        OnlineCheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var reference = $"MOCK-{request.InvoiceId}-{Guid.NewGuid():N}";
        var url = "/Invoices/MockCheckout?" + string.Join('&',
            $"invoiceId={request.InvoiceId}",
            $"amount={Uri.EscapeDataString(request.Amount.ToString(CultureInfo.InvariantCulture))}",
            $"currency={Uri.EscapeDataString(request.Currency)}",
            $"reference={Uri.EscapeDataString(reference)}");
        return Task.FromResult(new OnlineCheckoutResult(true, url, reference, null));
    }

    public bool VerifyWebhook(string payload, string signature)
    {
        var expected = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(expected),
            Encoding.ASCII.GetBytes(signature?.ToUpperInvariant() ?? string.Empty));
    }
}