using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ClaimFlow.Api.Infrastructure.Health;

public static class HealthEndpoints
{
    public const string LiveTag = "live";
    public const string ReadyTag = "ready";

    public static IEndpointRouteBuilder MapClaimFlowHealthChecks(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks(
            "/health/live",
            new HealthCheckOptions { Predicate = check => check.Tags.Contains(LiveTag), ResponseWriter = WriteJson }
        );

        app.MapHealthChecks(
            "/health/ready",
            new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag), ResponseWriter = WriteJson }
        );

        return app;
    }

    private static Task WriteJson(HttpContext context, HealthReport report)
    {
        return context.Response.WriteAsJsonAsync(
            new HealthCheckResponse(
                Status: report.Status.ToString(),
                DurationMs: Math.Round(report.TotalDuration.TotalMilliseconds, 1),
                Checks: report
                    .Entries.Select(entry => new HealthCheck(
                        Name: entry.Key,
                        Status: entry.Value.Status.ToString(),
                        DurationMs: Math.Round(entry.Value.Duration.TotalMilliseconds, 1)
                    ))
                    .ToList()
            )
        );
    }
}

public record HealthCheck(string Name, string Status, double DurationMs);

public record HealthCheckResponse(string Status, double DurationMs, List<HealthCheck> Checks);
