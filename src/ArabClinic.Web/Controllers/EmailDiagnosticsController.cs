using System.ComponentModel.DataAnnotations;

using ArabClinic.Application.Accounts;
using ArabClinic.Domain.Users;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArabClinic.Web.Controllers;

[ApiController]
[Route("api/admin/email")]
[Authorize(Roles = ClinicRoles.Admin)]
public sealed class EmailDiagnosticsController(
    IAccountMessageSender messageSender,
    ILogger<EmailDiagnosticsController> logger) : ControllerBase
{
    private static readonly Action<ILogger, Exception?> UnexpectedDeliveryFailure =
        LoggerMessage.Define(LogLevel.Error, new EventId(1, nameof(UnexpectedDeliveryFailure)),
            "The Brevo diagnostic email failed unexpectedly.");

    [HttpPost("test")]
    public async Task<IActionResult> SendTest(
        [FromBody] TestEmailRequest request,
        CancellationToken cancellationToken)
    {
        var recipient = request.Email.Trim();

        try
        {
            await messageSender.SendAsync(
                recipient,
                "ArabClinic Brevo test",
                "<h1>Brevo is connected</h1><p>This test email was sent successfully by ArabClinic.</p>",
                cancellationToken);

            return Ok(new
            {
                sent = true,
                recipient,
                message = "Brevo accepted the test email. Check the inbox and Brevo transactional logs."
            });
        }
        catch (InvalidOperationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Brevo email delivery failed.",
                detail: exception.Message);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            UnexpectedDeliveryFailure(logger, exception);
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Brevo email delivery failed.",
                detail: "The provider returned an unexpected response. Check the server log for details.");
        }
    }
}

public sealed class TestEmailRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; init; } = string.Empty;
}
