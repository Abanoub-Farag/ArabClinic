using Microsoft.Extensions.Diagnostics.HealthChecks;
namespace ArabClinic.Infrastructure.Persistence;
public sealed class DatabaseHealthCheck(ArabClinicDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) => await db.Database.CanConnectAsync(cancellationToken) ? HealthCheckResult.Healthy("Database connection succeeded.") : HealthCheckResult.Unhealthy("Database connection failed.");
}