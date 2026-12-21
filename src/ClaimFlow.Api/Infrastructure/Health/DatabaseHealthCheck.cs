using ClaimFlow.Api.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ClaimFlow.Api.Infrastructure.Health;

public sealed class DatabaseHealthCheck(ClaimFlowDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        return await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("PostgreSQL is not reachable");
    }
}
