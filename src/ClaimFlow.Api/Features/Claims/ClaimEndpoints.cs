using System.Threading.Tasks.Dataflow;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Domain;
using ClaimFlow.Api.Infrastructure;
using ClaimFlow.Api.Security;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ClaimFlow.Api.Features.Claims;

public static class ClaimEndpoints
{
    public static IEndpointRouteBuilder MapClaimEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/claims") //
            .WithTags("Claims")
            .RequireAuthorization()
            .RequireRateLimiting(ApiProtection.PerCallerPolicy);

        group.MapGet("/", ListClaims);
        group.MapGet("/{id:guid}", GetClaim);
        group.MapGet("/{id:guid}/history", GetHistory);
        group.MapGet("/{id:guid}/payout-estimate", GetPayoutEstimate);
        group.MapPost("/", CreateClaim).RequireRateLimiting(ApiProtection.CreateClaimPolicy);

        group.MapGet("/stats", GetStats).RequireAuthorization(AuthPolicies.AdjusterOnly);
        group.MapPost("/{id:guid}/approve", ApproveClaim).RequireAuthorization(AuthPolicies.AdjusterOnly);
        group.MapPost("/{id:guid}/reject", RejectClaim).RequireAuthorization(AuthPolicies.AdjusterOnly);
        group.MapPost("/{id:guid}/withdraw", WithdrawClaim);
        group.MapDelete("/{id:guid}", DeleteClaim).RequireAuthorization(AuthPolicies.AdjusterOnly);

        group.MapGet("/dashboard", Dashboard);

        return app;
    }

    private static async Task<Ok<List<ClaimResponse>>> ListClaims(
        ClaimStatus? status,
        IClaimRepository repository,
        ICurrentUser user,
        CancellationToken cancellationToken
    )
    {
        // Adjusters can view any claim, Customers only theirs
        var submittedBy = user.IsAdjuster ? null : user.Id;
        var claims = await repository.ListAsync(status, submittedBy, cancellationToken);
        return TypedResults.Ok(claims.Select(ClaimResponse.From).ToList());
    }

    private static async Task<Ok<List<ClaimStatsRow>>> GetStats(IClaimRepository repository, CancellationToken cancellationToken)
    {
        var claims = await repository.ListAsync(cancellationToken: cancellationToken);
        return TypedResults.Ok(
            claims
                .GroupBy(c => c.Status)
                .Select(g => new ClaimStatsRow(g.Key, g.Count(), g.Sum(c => c.ClaimedAmount)))
                .OrderBy(c => c.Status)
                .ToList()
        );
    }

    private static async Task<Results<Ok<ClaimResponse>, NotFound>> GetClaim(
        Guid id,
        IClaimRepository repository,
        ICurrentUser user,
        CancellationToken cancellationToken
    ) =>
        await repository.FindAsync(id, cancellationToken) is { } claim && user.CanSee(claim)
            ? TypedResults.Ok(ClaimResponse.From(claim))
            : TypedResults.NotFound();

    private static async Task<Results<Ok<ClaimHistoryResponse>, NotFound>> GetHistory(
        Guid id,
        IClaimRepository repository,
        ICurrentUser user,
        CancellationToken cancellationToken
    )
    {
        return await repository.FindAsync(id, cancellationToken) is { } claim && user.CanSee(claim)
            ? TypedResults.Ok(ClaimHistoryResponse.From(claim))
            : TypedResults.NotFound();
    }

    private static async Task<Results<Created<ClaimResponse>, ValidationProblem>> CreateClaim(
        CreateClaimRequest request,
        IClaimRepository repository,
        IPolicyRepository policies,
        ILogger<Claim> logger,
        ICurrentUser user,
        CancellationToken cancellationToken = default
    )
    {
        var policy = await policies.FindByNumberAsync(request.PolicyNumber, cancellationToken);
        // Even if policy exists but user is not allowed to use it - response that policy doesnt exist (so nobody could guess by trying policy numbers).
        if (policy is null || !user.CanUse(policy))
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    [nameof(request.PolicyNumber)] = [$"Policy {request.PolicyNumber} does not exist."],
                }
            );
        }

        if (!policy.Covers(request.IncidentDate))
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    [nameof(request.IncidentDate)] =
                    [
                        $"Policy {request.PolicyNumber} covers {policy.StartDate:yyyy-MM-dd} to {policy.EndDate:yyyy-MM-dd}",
                    ],
                }
            );
        }

        var claim = new Claim
        {
            PolicyNumber = request.PolicyNumber,
            LossDescription = request.LossDescription,
            ClaimedAmount = request.ClaimedAmount,
            IncidentDate = request.IncidentDate,
            SubmittedBy = user.Id,
        };

        await repository.AddAsync(claim, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        logger.ClaimSubmitted(claim.Id, claim.PolicyNumber, claim.ClaimedAmount);
        return TypedResults.Created($"/claims/{claim.Id}", ClaimResponse.From(claim));
    }

    private static async Task<Results<Ok<ClaimResponse>, NotFound, Conflict<string>>> ApproveClaim(
        Guid id,
        ReviewClaimRequest request,
        IClaimRepository repository,
        ICurrentUser user,
        ILogger<Claim> logger,
        CancellationToken cancellationToken
    )
    {
        if (await repository.FindAsync(id, cancellationToken) is not { } claim)
        {
            logger.ClaimNotFound(id);
            return TypedResults.NotFound();
        }

        claim.Approve(user.Id, request.Note);
        await repository.SaveChangesAsync(cancellationToken);

        logger.ClaimApproved(claim.Id);
        return TypedResults.Ok(ClaimResponse.From(claim));
    }

    private static async Task<Results<Ok<ClaimResponse>, NotFound, Conflict<string>>> RejectClaim(
        Guid id,
        RejectClaimRequest request,
        IClaimRepository repository,
        ICurrentUser user,
        ILogger<Claim> logger,
        CancellationToken cancellationToken
    )
    {
        if (await repository.FindAsync(id, cancellationToken) is not { } claim)
        {
            logger.ClaimNotFound(id);
            return TypedResults.NotFound();
        }

        claim.Reject(user.Id, request.Reason);
        await repository.SaveChangesAsync(cancellationToken);

        logger.ClaimRejected(claim.Id, request.Reason);
        return TypedResults.Ok(ClaimResponse.From(claim));
    }

    private static async Task<Results<Ok, NotFound, Conflict>> WithdrawClaim(
        Guid id,
        WithdrawClaimRequest request,
        IClaimRepository repository,
        ICurrentUser user,
        ILogger<Claim> logger,
        CancellationToken cancellationToken
    )
    {
        var claim = await repository.FindAsync(id, cancellationToken);
        if (claim is null || !user.IsOwner(claim))
        {
            return TypedResults.NotFound();
        }

        claim.Withdraw(user.Id, request.Note);
        await repository.SaveChangesAsync(cancellationToken);

        logger.ClaimWithdrawn(claim.Id);
        return TypedResults.Ok();
    }

    private static async Task<Results<NoContent, NotFound>> DeleteClaim(
        Guid id,
        IClaimRepository repository,
        ICurrentUser user,
        CancellationToken cancellationToken
    )
    {
        var claim = await repository.FindAsync(id, cancellationToken);
        if (claim is null)
        {
            return TypedResults.NotFound();
        }

        claim.Delete(user.Id, note: null);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Ok<DashboardResponse>> Dashboard(IClaimRepository repository, CancellationToken cancellationToken)
    {
        var submitted = repository.ListAsync(ClaimStatus.Submitted, null, cancellationToken);
        var inReview = repository.ListAsync(ClaimStatus.InReview, null, cancellationToken);

        await Task.WhenAll(submitted, inReview);

        return TypedResults.Ok(new DashboardResponse(submitted.Result.Count, inReview.Result.Count));
    }

    private static async Task<Results<Ok<PayoutEstimateResponse>, NotFound>> GetPayoutEstimate(
        Guid id,
        IClaimRepository repository,
        IPolicyRepository policies,
        ICurrentUser user,
        CancellationToken cancellationToken
    )
    {
        if (
            await repository.FindAsync(id, cancellationToken) is not { } claim
            || !user.CanSee(claim)
            || await policies.FindByNumberAsync(claim.PolicyNumber, cancellationToken) is not { } policy
        )
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(
            new PayoutEstimateResponse(
                claim.Id,
                claim.ClaimedAmount,
                policy.Deductible,
                policy.CoverageLimit,
                policy.EstimatePayout(claim.ClaimedAmount)
            )
        );
    }
}

public sealed record ClaimStatsRow(ClaimStatus Status, int Count, decimal TotalClaimed);

public sealed record DashboardResponse(int Submitted, int InReview);

public sealed record PayoutEstimateResponse(
    Guid ClaimId,
    decimal ClaimedAmount,
    decimal Deductible,
    decimal CoverageLimit,
    decimal EstimatedPayout
);
