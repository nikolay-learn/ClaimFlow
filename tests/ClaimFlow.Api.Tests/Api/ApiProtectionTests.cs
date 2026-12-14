using System.Net;
using ClaimFlow.Api.Infrastructure;

namespace ClaimFlow.Api.Tests.Api;

public sealed class ApiProtectionTests(ClaimFlowApiFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Forth_request_in_the_window_gets_429_with_retry_after()
    {
        using var limitedFactory = factory.WithWebHostBuilder(b => b.UseSetting("ApiProtection:PermitLimit", "3"));
        var client = limitedFactory.CreateClient();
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
}
