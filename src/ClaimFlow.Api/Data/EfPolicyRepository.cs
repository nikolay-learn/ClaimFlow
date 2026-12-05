using ClaimFlow.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Data;

public sealed class EfPolicyRepository(ClaimFlowDbContext db) : IPolicyRepository
{
    public Task<Policy?> FindByNumberAsync(string policyNumber, CancellationToken cancellationToken = default)
    {
        return db
            .Policies.AsNoTracking() //
            .FirstOrDefaultAsync(p => p.PolicyNumber == policyNumber, cancellationToken);
    }
}
