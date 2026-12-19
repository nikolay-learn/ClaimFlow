using ClaimFlow.Api.Data;
using ClaimFlow.Api.Domain;
using ClaimFlow.Api.Features.Claims;
using ClaimFlow.Api.Security;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Features.Policies;

public static class PolicyEndpoint
{
    public static IEndpointRouteBuilder MapPolicyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/policies").WithTags("Policies").RequireAuthorization();

        group.MapGet("/{policyNumber}", GetPolicy);
        group.MapGet("/{policyNumber}/claims", GetClaimsForPolicy);

        return app;
    }

    private static async Task<Results<Ok<PolicyResponse>, NotFound>> GetPolicy(
        string policyNumber,
        ICurrentUser user,
        IPolicyRepository policies,
        CancellationToken cancellationToken
    )
    {
        return await policies.FindByNumberAsync(policyNumber, cancellationToken) is { } policy && user.CanUse(policy)
            ? TypedResults.Ok(PolicyResponse.From(policy))
            : TypedResults.NotFound();
    }

    private static async Task<Results<Ok<List<ClaimResponse>>, NotFound, BadRequest>> GetClaimsForPolicy(
        string policyNumber,
        IClaimRepository repository,
        IPolicyRepository policies,
        CancellationToken cancellationToken
    )
    {
        var policy = await policies.FindByNumberAsync(policyNumber, cancellationToken);
        if (policy is null)
        {
            return TypedResults.NotFound();
        }

        var claims = await repository.ListByPolicyAsync(policyNumber, cancellationToken);
        return TypedResults.Ok(claims.Select(ClaimResponse.From).ToList());
    }
}

public sealed record PolicyResponse(
    string PolicyNumber,
    string HolderName,
    ProductLine ProductLine,
    decimal Deductible,
    decimal CoverageLimit,
    DateOnly StartDate,
    DateOnly EndDate
)
{
    public static PolicyResponse From(Policy p) =>
        new(p.PolicyNumber, p.HolderName, p.ProductLine, p.Deductible, p.CoverageLimit, p.StartDate, p.EndDate);
}
