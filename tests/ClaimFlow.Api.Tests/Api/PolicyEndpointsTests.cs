using System.ComponentModel;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimFlow.Api.Features.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace ClaimFlow.Api.Tests.Api;

public class PolicyEndpointsTests(ClaimFlowApiFactory factory) : IClassFixture<ClaimFlowApiFactory>
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly HttpClient _adjuster = factory.CreateClientAs("adjuster-1", "adjuster");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DateOnly DaysAgo(int days) => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-days);

    [Fact]
    public async Task List_claims_by_missing_policy_number_throws_404()
    {
        var response = await _adjuster.GetAsync("/policies/POL-999999/claims", Ct);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Should_list_claims_by_policy_number()
    {
        var claims = await _adjuster.GetFromJsonAsync<List<ClaimResponse>>("/claims", _json, Ct);
        Assert.True(claims is not null, "Test expects storage to have claims");

        var policiesWithSeveralClaims = claims.GroupBy(c => c.PolicyNumber).Where(g => g.Count() > 1);
        var policy = policiesWithSeveralClaims.FirstOrDefault();
        Assert.True(policy is not null, "Test expects storage to have policy with several claims");

        var claimsByPolicy = await _adjuster.GetFromJsonAsync<List<ClaimResponse>>($"/policies/{policy.Key}/claims", _json, Ct);
        Assert.NotNull(claimsByPolicy);
        Assert.Equal(policy.Count(), claimsByPolicy.Count);
    }
}
