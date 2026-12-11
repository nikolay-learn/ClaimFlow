using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimFlow.Api.Features.Claims;

namespace ClaimFlow.Api.Tests.Api;

public class AuthorizationTests(ClaimFlowApiFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Customer_gets_404_for_someone_else_claim()
    {
        var all = await _adjuster.GetFromJsonAsync<List<ClaimResponse>>("/claims", _json, Ct);
        var ivanClaim = all!.First(c => c.SubmittedBy == "customer-1");

        var response = await _customer.GetAsync($"/claims/${ivanClaim.Id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
