using System.Net;
using System.Net.Http.Json;
using ClaimFlow.Api.Infrastructure.Health;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ClaimFlow.Api.Tests.Api;

public class HealthTests(ClaimFlowApiFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Failing_dependency_makes_app_unready_but_still_alive()
    {
        using var degraded = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(services =>
                services.AddHealthChecks().AddCheck("payments-api", () => HealthCheckResult.Unhealthy(), tags: ["ready"])
            )
        );
        using var client = degraded.CreateClient();

        var ready = await client.GetAsync("/health/ready", Ct);
        var live = await client.GetAsync("/health/live", Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }

    [Fact]
    public async Task Ready_checks_the_database()
    {
        using var client = factory.CreateClient();

        var ready = await client.GetAsync("/health/ready", Ct);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);

        var content = await ready.Content.ReadFromJsonAsync<HealthCheckResponse>(_json, Ct);
        Assert.NotNull(content);
        Assert.Contains("database", content.Checks.Select(c => c.Name).ToList());
    }
}
