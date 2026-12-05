using ClaimFlow.Api.Data;
using ClaimFlow.Api.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ClaimFlow.Api.Features.Policies;

public static class PolicyEndpoint
{
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/policies").WithTags("Policies");

        group.MapGet("/{policyNumber}", GetPolicy);

        return app;
    }

    private static async Task<Results<Ok<PolicyResponse>, NotFound>> GetPolicy(
        string policyNumber,
        IPolicyRepository policies,
        CancellationToken cancellationToken
    )
    {
        return await policies.FindByNumberAsync(policyNumber, cancellationToken) is { } policy
            ? TypedResults.Ok(PolicyResponse.From(policy))
            : TypedResults.NotFound();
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
