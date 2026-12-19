using System.Net;
using System.Net.Http.Json;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Features.Claims;
using ClaimFlow.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Tests.Api;

public sealed class ApiProtectionTests(ClaimFlowApiFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Forth_request_in_the_window_gets_429_with_retry_after()
    {
        using var limitedFactory = factory.WithWebHostBuilder(b => b.UseSetting("ApiProtection:PermitLimit", "3"));
        using var client = limitedFactory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, "busy-user");
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "customer");

        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/claims", Ct)).StatusCode);
        }

        var limited = await client.GetAsync("/claims", Ct);

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.NotNull(limited.Headers.RetryAfter);
    }

    [Fact]
    public async Task Create_claim_is_limited_by_separate_policy()
    {
        using var limitedFactory = factory.WithWebHostBuilder(b =>
            b.UseSetting("ApiProtection:PermitLimit", "100").UseSetting("ApiProtection:CreateClaim:PermitLimit", "1")
        );
        using var client = limitedFactory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, SeedData.Names.Customer1);
        client.DefaultRequestHeaders.Add(TestAuthHandler.RolesHeader, "customer");

        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/claims", Ct)).StatusCode);
        }

        var success = await client.PostAsJsonAsync("/claims", new CreateClaimRequest("POL-123456", "Should succeed", 1000, DaysAgo(2)), Ct);
        Assert.Equal(HttpStatusCode.Created, success.StatusCode);

        var fail = await client.PostAsJsonAsync("/claims", new CreateClaimRequest("POL-123456", "Should fail", 333, DaysAgo(2)), Ct);
        Assert.Equal(HttpStatusCode.TooManyRequests, fail.StatusCode);
    }
}
