using ClaimFlow.Api.Domain;

namespace ClaimFlow.Api.Data;

public interface IPolicyRepository
{
    Task<Policy?> FindByNumberAsync(string policyNumber, CancellationToken cancellationToken = default);
}
