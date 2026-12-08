using System.Security.Claims;
using System.Text.Json;

using ArabClinic.Application.Invoices;
using ArabClinic.Domain.Users;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace ArabClinic.Web.Controllers;

[Authorize]
public sealed class InvoicesController(
    IBillingService billingService,
    IOnlinePaymentGateway paymentGateway,
    IConfiguration configuration) : Controller
{
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> Index(string? status, CancellationToken cancellationToken)
    {
        ViewData["CurrentStatus"] = status ?? "All";
        var invoices = await billingService.GetAllAsync(status, cancellationToken: cancellationToken);
        return View(invoices);
    }

    [Authorize(Roles = ClinicRoles.Patient)]
    public async Task<IActionResult> My(string? status, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var patientId)) return Challenge();
        ViewData["CurrentStatus"] = status ?? "All";
        ViewData["PatientInvoiceList"] = true;
        return View("Index", await billingService.GetAllAsync(status, patientId, cancellationToken));
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var invoice = await billingService.GetByIdAsync(id, cancellationToken);
        if (invoice == null)
        {
            return NotFound();
        }
        if (!User.IsInRole(ClinicRoles.Admin) && invoice.PatientId.ToString() != User.FindFirstValue(ClaimTypes.NameIdentifier)) return Forbid();

        return View(invoice);
    }

    public async Task<IActionResult> ByAppointment(int appointmentId, CancellationToken cancellationToken)
    {
        var invoice = await billingService.GetByAppointmentIdAsync(appointmentId, cancellationToken);
        if (invoice == null)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Details), new { id = invoice.InvoiceId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = ClinicRoles.Admin)]
    public async Task<IActionResult> Pay(RecordPaymentRequest request, CancellationToken cancellationToken)
    {
        var (success, errorMessage) = await billingService.RecordPaymentAsync(request, cancellationToken);
        if (!success)
        {
            TempData["PaymentError"] = errorMessage ?? "Payment could not be processed.";
        }
        else
        {
            TempData["PaymentSuccess"] = $"Payment of {request.Amount:C} successfully recorded.";
        }

        return RedirectToAction(nameof(Details), new { id = request.InvoiceId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(int id, CancellationToken cancellationToken)
    {
        var invoice = await billingService.GetByIdAsync(id, cancellationToken);
        if (invoice is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!User.IsInRole(ClinicRoles.Admin) && invoice.PatientId.ToString() != userId) return Forbid();
        if (invoice.Status == "Cancelled" || invoice.RemainingBalance <= 0)
            return RedirectToAction(nameof(Details), new { id });

        var returnUrl = Url.Action(nameof(Details), "Invoices", new { id }, Request.Scheme)!;
        var webhookUrl = Url.Action(nameof(Webhook), "Invoices", null, Request.Scheme)!;
        var result = await paymentGateway.CreateCheckoutAsync(
            new(id, invoice.RemainingBalance, configuration["Payments:Currency"] ?? "EGP", returnUrl, webhookUrl),
            cancellationToken);

        if (!result.Success || result.CheckoutUrl is null)
        {
            TempData["PaymentError"] = result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }

        return Redirect(result.CheckoutUrl);
    }

    [HttpGet]
    public async Task<IActionResult> MockCheckout(int invoiceId, decimal amount, string currency, string reference, CancellationToken cancellationToken)
    {
        if (!string.Equals(configuration["Payments:Provider"], "Mock", StringComparison.OrdinalIgnoreCase)) return NotFound();
        var invoice = await billingService.GetByIdAsync(invoiceId, cancellationToken);
        if (invoice is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!User.IsInRole(ClinicRoles.Admin) && invoice.PatientId.ToString() != userId) return Forbid();
        ViewBag.Currency = currency;
        ViewBag.Reference = reference;
        ViewBag.Amount = Math.Min(amount, invoice.RemainingBalance);
        return View(invoice);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteMockCheckout(int invoiceId, decimal amount, string reference, CancellationToken cancellationToken)
    {
        if (!string.Equals(configuration["Payments:Provider"], "Mock", StringComparison.OrdinalIgnoreCase)) return NotFound();
        var invoice = await billingService.GetByIdAsync(invoiceId, cancellationToken);
        if (invoice is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!User.IsInRole(ClinicRoles.Admin) && invoice.PatientId.ToString() != userId) return Forbid();
        var safeAmount = Math.Min(amount, invoice.RemainingBalance);
        var result = await billingService.RecordPaymentAsync(new(invoiceId, safeAmount, "Mock online", reference), cancellationToken);
        TempData[result.Success ? "PaymentSuccess" : "PaymentError"] = result.Success
            ? "Mock online payment completed successfully."
            : result.ErrorMessage;
        return RedirectToAction(nameof(Details), new { id = invoiceId });
    }

    [AllowAnonymous, HttpPost, IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);
        var signature = Request.Headers["X-Signature"].ToString();
        if (!paymentGateway.VerifyWebhook(payload, signature)) return Unauthorized();

        try
        {
            using var json = JsonDocument.Parse(payload);
            var root = json.RootElement;
            if (!root.TryGetProperty("status", out var status) || status.GetString() != "paid") return Ok();
            if (!root.TryGetProperty("invoiceId", out var invoiceValue) ||
                !invoiceValue.TryGetInt32(out var invoiceId) ||
                !root.TryGetProperty("amount", out var amountValue) ||
                !amountValue.TryGetDecimal(out var amount))
                return BadRequest("The payment payload is invalid.");

            var reference = root.TryGetProperty("reference", out var value) ? value.GetString() : null;
            if (string.IsNullOrWhiteSpace(reference)) return BadRequest("A transaction reference is required.");

            var result = await billingService.RecordPaymentAsync(
                new(invoiceId, amount, "Online", reference), cancellationToken);
            return result.Success ? Ok() : BadRequest(result.ErrorMessage);
        }
        catch (JsonException)
        {
            return BadRequest("The payment payload is not valid JSON.");
        }
    }
}