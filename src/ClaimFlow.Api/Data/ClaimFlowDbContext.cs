using ClaimFlow.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Data;

public sealed class ClaimFlowDbContext(DbContextOptions<ClaimFlowDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClaimFlowDbContext).Assembly);
    }
}
