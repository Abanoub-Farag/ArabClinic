using System.Security.Claims;

using ArabClinic.Domain.Common;
using ArabClinic.Infrastructure.Persistence;
namespace ArabClinic.Web;
public sealed class AuditLoggingMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ArabClinicDbContext db)
    {
        await next(context);
        if (context.Request.Method is not ("POST" or "PUT" or "PATCH" or "DELETE") || context.Response.StatusCode >= 400) return;
        db.AuditLogs.Add(new AuditLog { UserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier), Action = context.Request.Method, EntityType = context.Request.RouteValues["controller"]?.ToString() ?? "Unknown", EntityId = context.Request.RouteValues["id"]?.ToString(), Details = context.Request.Path, IpAddress = context.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(context.RequestAborted);
    }
}