using ClaimFlow.Api.Domain;

namespace ClaimFlow.Api.Data;

public sealed class InMemoryPolicyRepository : IPolicyRepository
{
    private readonly Dictionary<string, Policy> _policies = SeedData.Policies().ToDictionary(p => p.PolicyNumber);

    public Task<Policy?> FindByNumberAsync(string policyNumber, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_policies.GetValueOrDefault(policyNumber));
    }
}
