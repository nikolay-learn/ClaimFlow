using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Domain;
using ClaimFlow.Api.Features.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Renci.SshNet.Sftp;

namespace ClaimFlow.Api.Tests.Api;

public class SecurityReviewTests(ClaimFlowApiFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public void Every_endpoint_requires_sign_in_unless_is_public()
    {
        string[] publicByDesign = ["/", "/health/live", "/health/ready", "/settings"];

        var unprotected = factory
            .Services.GetRequiredService<EndpointDataSource>()
            .Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAuthorizeData>() is null)
            .Select(e => e.RoutePattern.RawText)
            .Where(route => !publicByDesign.Contains(route))
            .ToList();

        Assert.Empty(unprotected);
    }

    [Fact]
    public async Task Claim_fields_the_client_must_not_set_are_ignored()
    {
        // trying to send all claim fields, but backend should apply only acceptable ones
        // so user wont be able to for ex specify any Status he wants (bypassing Status check flow)
        var hackedClaim = new Claim
        {
            PolicyNumber = "POL-123456",
            LossDescription = "Policy with excessive fields",
            ClaimedAmount = 500,
            SubmittedBy = "first-hacker-on-the-earch",
            IncidentDate = DaysAgo(2),
        };
        hackedClaim.Approve("first-hacker-on-the-earth", "Approved by hacker");
        var body = JsonSerializer.Serialize(hackedClaim, _json);

        var response = await _customer1.PostAsync("/claims", new StringContent(body, Encoding.UTF8, "application/json"), Ct);
        var claim = await response.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(ClaimStatus.Submitted, claim!.Status);
        Assert.Equal(SeedData.Names.Customer1, claim.SubmittedBy);
    }

    [Fact]
    public async Task Customer_gets_404_for_someone_elses_policy()
    {
        string customer2Policy = SeedData.PoliciesForUser(SeedData.Names.Customer2).Select(p => p.PolicyNumber).First();

        var fail = await _customer1.GetAsync($"/policies/{customer2Policy}", Ct);
        Assert.Equal(HttpStatusCode.NotFound, fail.StatusCode);

        var success = await _customer2.GetAsync($"/policies/{customer2Policy}", Ct);
        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
    }

    [Fact]
    public async Task Customer_cannot_claim_on_someone_else_policy()
    {
        string customer2Policy = SeedData.PoliciesForUser(SeedData.Names.Customer2).Select(p => p.PolicyNumber).First();

        var request = new CreateClaimRequest(customer2Policy, "Claim with other user policy should fail", 1000, DaysAgo(2));

        var fail = await _customer1.PostAsJsonAsync("/claims", request, Ct);
        var problem = await fail.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(_json, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, fail.StatusCode);
        Assert.NotNull(problem);
        Assert.Contains(nameof(CreateClaimRequest.PolicyNumber), problem.Errors.Keys);

        var success = await _customer2.PostAsJsonAsync("/claims", request, Ct);
        var claim = await success.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);
        Assert.Equal(HttpStatusCode.Created, success.StatusCode);
        Assert.NotNull(claim);
        Assert.Equal(request.PolicyNumber, claim.PolicyNumber);
        Assert.Equal(request.LossDescription, claim.Description);
        Assert.Equal(request.ClaimedAmount, claim.ClaimAmount);
        Assert.Equal(SeedData.Names.Customer2, claim.SubmittedBy);
    }
}
