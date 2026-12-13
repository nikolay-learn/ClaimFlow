using ClaimFlow.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Data;

public sealed class EfClaimRepository(ClaimFlowDbContext db) : IClaimRepository
{
    public async Task<IReadOnlyList<Claim>> ListAsync(
        ClaimStatus? status = null,
        string? submittedBy = null,
        CancellationToken cancellationToken = default
    )
    {
        IQueryable<Claim> query = db.Claims.AsNoTracking();

        if (status is not null)
        {
            query = query.Where(c => c.Status == status);
        }

        if (submittedBy is not null)
        {
            query = query.Where(c => c.SubmittedBy == submittedBy);
        }

        return await query //
            .OrderByDescending(c => c.IncidentDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Claim>> ListByPolicyAsync(string policyNumber, CancellationToken cancellationToken = default)
    {
        return await db
            .Claims.AsNoTracking()
            .Where(c => c.PolicyNumber == policyNumber)
            .OrderByDescending(c => c.IncidentDate)
            .ToListAsync(cancellationToken);
    }

    public Task<Claim?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db
            .Claims.Include(c => c.History) //
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public Task AddAsync(Claim claim, CancellationToken cancellationToken = default)
    {
        db.Claims.Add(claim);
        return Task.CompletedTask;
    }

    public async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        int deleted = await db
            .Claims //
            .Where(c => c.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted > 0;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
