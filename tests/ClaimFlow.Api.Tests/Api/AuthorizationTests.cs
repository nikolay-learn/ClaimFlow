using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Features.Claims;

namespace ClaimFlow.Api.Tests.Api;

public class AuthorizationTests(ClaimFlowApiFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Customer_gets_404_for_someone_else_claim()
    {
        var all = await _adjuster.GetFromJsonAsync<List<ClaimResponse>>("/claims", _json, Ct);
        var ivanClaim = all!.First(c => c.SubmittedBy == "customer-1");

        var response = await _customer1.GetAsync($"/claims/${ivanClaim.Id}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task New_claim_belongs_to_the_caller()
    {
        var customer1Policy = SeedData.PoliciesForUser(SeedData.Names.Customer1).Select(p => p.PolicyNumber).First();
        var response1 = await _customer1.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest(customer1Policy, "Customer 1 claim", 1000, DaysAgo(2)),
            Ct
        );
        var claim1 = await response1.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);
        Assert.Equal(HttpStatusCode.Created, response1.StatusCode);
        Assert.NotNull(claim1);
        Assert.Equal(SeedData.Names.Customer1, claim1.SubmittedBy);

        var customer2Policy = SeedData.PoliciesForUser(SeedData.Names.Customer2).Select(p => p.PolicyNumber).First();
        var response2 = await _customer2.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest(customer2Policy, "Customer 2 claim", 2000, DaysAgo(2)),
            Ct
        );
        var claim2 = await response2.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);
        Assert.Equal(HttpStatusCode.Created, response2.StatusCode);
        Assert.NotNull(claim2);
        Assert.Equal(SeedData.Names.Customer2, claim2.SubmittedBy);
    }
}
