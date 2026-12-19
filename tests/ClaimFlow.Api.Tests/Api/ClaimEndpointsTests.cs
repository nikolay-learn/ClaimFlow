using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Domain;
using ClaimFlow.Api.Features.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ClaimFlow.Api.Tests.Api;

public class ClaimEndpointsTests(ClaimFlowApiFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task Anonymous_caller_gets_401()
    {
        HttpResponseMessage response = await factory.CreateClient().GetAsync("/claims", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Claim_on_unknown_policy_returns_400()
    {
        var request = new CreateClaimRequest("POL-999999", "Claim with unknown policy", 1000m, DaysAgo(2));

        var response = await _adjuster.PostAsJsonAsync("/claims", request, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(Ct);
        Assert.Contains("PolicyNumber", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Payout_estimate_uses_the_policy_deductible_and_limit()
    {
        var created = await _adjuster.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-300555", "Water leak in the bathroom ceiling", 900m, DaysAgo(2)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var estimate = await _adjuster.GetFromJsonAsync<PayoutEstimateResponse>(
            $"/claims/{claim!.Id}/payout-estimate",
            _json,
            Ct
        );

        Assert.Equal(600m, estimate!.EstimatedPayout);
    }

    [Fact]
    public async Task Created_claim_can_be_fetched_by_id()
    {
        // Arrange
        var request = new CreateClaimRequest("POL-420017", "Water leak in the bathroom ceiling", 900m, DaysAgo(2));

        // Act
        HttpResponseMessage created = await _adjuster.PostAsJsonAsync("/claims/", request, Ct);
        var body = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);
        var fetched = await _adjuster.GetFromJsonAsync<ClaimResponse>($"/claims/{body!.Id}", _json, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal($"/claims/{body.Id}", created.Headers.Location?.ToString());
        Assert.Equal(ClaimStatus.Submitted, body.Status);
        Assert.Equal(body, fetched);
    }

    [Fact]
    public async Task Invalid_claim_returns_400_with_field_errors()
    {
        // Arrange
        var request = new CreateClaimRequest("Bad", "short", 0.0m, DaysAgo(0));

        // Act
        HttpResponseMessage response = await _adjuster.PostAsJsonAsync("/claims", request, Ct);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(Ct);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("PolicyNumber", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Approving_a_rejected_claim_returns_409()
    {
        var rejected = await _adjuster.GetFromJsonAsync<List<ClaimResponse>>("/claims?status=Rejected", _json, Ct);

        HttpResponseMessage response = await _adjuster.PostAsJsonAsync(
            $"/claims/{rejected![0].Id}/approve",
            new ReviewClaimRequest("Looks fine"),
            Ct
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_claim_returns_404()
    {
        HttpResponseMessage response = await _adjuster.GetAsync($"/claims/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("1")]
    [InlineData(" 1")]
    [InlineData("      ")]
    public async Task Rejecting_claim_with_empty_or_short_reason_returns_400_with_error_for_Reason(string reason)
    {
        var submitted = await _adjuster.GetFromJsonAsync<List<ClaimResponse>>("/claims?status=Submitted", _json, Ct);

        HttpResponseMessage response = await _adjuster.PostAsJsonAsync(
            $"/claims/{submitted![0].Id}/reject",
            new RejectClaimRequest(reason),
            Ct
        );

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Reason", problem!.Errors.Keys);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData(" 1234")]
    public async Task Rejecting_claim_is_allowed_only_with_enough_Reason_length(string reason)
    {
        var submitted = await _adjuster.GetFromJsonAsync<List<ClaimResponse>>("/claims?status=Submitted", _json, Ct);

        var response = await _adjuster.PostAsJsonAsync($"/claims/{submitted![0].Id}/reject", new RejectClaimRequest(reason), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Max_claim_amount_comes_from_configuration()
    {
        using var customFactory = factory.WithWebHostBuilder(builder => builder.UseSetting("ClaimRules:MaxClaimAmount", "1000"));

        using var client = customFactory.CreateClientAs("adjuster-1", "adjuster");

        var response = await client.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "MaxClaimAmount from config", 1500m, DaysAgo(1)),
            Ct
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("123456789012", false)]
    [InlineData("123456", true)]
    public async Task Rejecting_claim_is_not_allowed_with_too_big_Reason_length(
        string reason,
        bool shouldBeValid,
        int maxLength = 10
    )
    {
        using var customFactory = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ClaimRules:MaxNotesLength", maxLength + "")
        );

        using var _client = customFactory.CreateClientAs("adjuster-1", "adjuster");

        var createResponse = await _client.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "Claim to test too long reason", 1000m, DaysAgo(2)),
            Ct
        );
        var claim = await createResponse.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var response = await _client.PostAsJsonAsync($"/claims/{claim!.Id}/reject", new RejectClaimRequest(reason), Ct);

        if (shouldBeValid)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        else
        {
            var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(Ct);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("Reason", problem!.Errors.Keys);
        }
    }

    [Fact]
    public async Task Withdrawing_someone_else_claim_returns_404()
    {
        var created = await _customer1.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "Test withdraw", 1000, DaysAgo(2)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var response = await _customer2.PostAsJsonAsync(
            $"/claims/{claim!.Id}/withdraw",
            new WithdrawClaimRequest("Changed my mind"),
            Ct
        );
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Is_able_to_withdraw_my_own_task_only()
    {
        var created = await _customer1.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "Test withdraw", 1000, DaysAgo(2)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var response = await _customer1.PostAsJsonAsync(
            $"/claims/{claim!.Id}/withdraw",
            new WithdrawClaimRequest("Changed my mind"),
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Withdrawing_claim_with_status_other_than_Submitted_throws_409()
    {
        var created = await _customer1.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "Test withdraw", 1000, DaysAgo(2)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var approved = await _adjuster.PostAsJsonAsync($"/claims/{claim!.Id}/approve", new ReviewClaimRequest(), Ct);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);

        var response = await _customer1.PostAsJsonAsync(
            $"/claims/{claim!.Id}/withdraw",
            new WithdrawClaimRequest("Changed my mind"),
            Ct
        );
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Approval_appears_in_the_history_with_the_reviewer()
    {
        var created = await _customer1.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "For history", 1001, DaysAgo(2)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var history = await _customer1.GetFromJsonAsync<ClaimHistoryResponse>($"/claims/{claim!.Id}/history", _json, Ct);
        Assert.Empty(history!.Changes);

        var approved = await _adjuster.PostAsJsonAsync($"/claims/{claim.Id}/approve", new ReviewClaimRequest("Ok for me"), Ct);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);

        history = await _customer1.GetFromJsonAsync<ClaimHistoryResponse>($"/claims/{claim!.Id}/history", _json, Ct);
        var change = Assert.Single(history!.Changes);
        Assert.Equal(SeedData.Names.Adjuster, change.By);
        Assert.Equal(ClaimStatus.Approved, change.To);
        Assert.Equal("Ok for me", change.Note);
    }

    [Fact]
    public async Task Only_adjusters_can_delete_claims()
    {
        var created = await _customer1.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "Will delete", 100, DaysAgo(2)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var customerResponse = await _customer1.DeleteAsync($"/claims/{claim!.Id}", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, customerResponse.StatusCode);

        var adjusterResponse = await _adjuster.DeleteAsync($"/claims/{claim!.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, adjusterResponse.StatusCode);
    }

    [Fact]
    public async Task Only_adjusters_can_approve_claims()
    {
        var created = await _customer1.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "Will delete", 100, DaysAgo(2)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var customerResponse = await _customer1.PostAsJsonAsync(
            $"/claims/{claim!.Id}/approve",
            new ReviewClaimRequest("Ok from my side"),
            Ct
        );
        Assert.Equal(HttpStatusCode.Forbidden, customerResponse.StatusCode);

        var adjusterResponse = await _adjuster.PostAsJsonAsync(
            $"/claims/{claim!.Id}/approve",
            new ReviewClaimRequest("Ok from my side"),
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, adjusterResponse.StatusCode);
    }

    [Fact]
    public async Task Only_adjusters_can_reject_claims()
    {
        var created = await _customer1.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "Will delete", 100, DaysAgo(2)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var customerResponse = await _customer1.PostAsJsonAsync(
            $"/claims/{claim!.Id}/reject",
            new RejectClaimRequest("Ok from my side"),
            Ct
        );
        Assert.Equal(HttpStatusCode.Forbidden, customerResponse.StatusCode);

        var adjusterResponse = await _adjuster.PostAsJsonAsync(
            $"/claims/{claim!.Id}/reject",
            new RejectClaimRequest("Ok from my side"),
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, adjusterResponse.StatusCode);
    }

    [Fact]
    public async Task Deleted_claim_remains_in_database_but_only_marked_as_Deleted_and_not_listed()
    {
        var created = await _customer1.PostAsJsonAsync(
            "/claims",
            new CreateClaimRequest("POL-123456", "Will mark as deleted", 1000, DaysAgo(2)),
            Ct
        );
        var claim = await created.Content.ReadFromJsonAsync<ClaimResponse>(_json, Ct);

        var deleted = await _adjuster.DeleteAsync($"/claims/{claim!.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        // list should not contain it (because by default database filters out with Deleted status)
        var list = await _customer1.GetFromJsonAsync<List<ClaimResponse>>("/claims", _json, Ct);
        Assert.NotNull(list);
        Assert.DoesNotContain(list, c => c.Id == claim.Id);

        // But taking it directly (when switch off default database filters) should have Deleted status
        using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ClaimFlowDbContext>();
        var updated = dbContext
            .Claims //
            .IgnoreQueryFilters()
            .Include(c => c.History)
            .Where(c => c.Id == claim.Id)
            .FirstOrDefault();
        Assert.NotNull(updated);
        Assert.Equal(claim.Id, updated.Id);
        Assert.Equal(ClaimStatus.Deleted, updated!.Status);
        // and the last history item should be Deleted
        Assert.Collection(updated.History, e => Assert.Equal(ClaimStatus.Deleted, e.ToStatus));
    }
}
