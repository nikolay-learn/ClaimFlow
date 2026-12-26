using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClaimFlow.Api.Data;

public sealed class ClaimFlowDbContextFactory : IDesignTimeDbContextFactory<ClaimFlowDbContext>
{
    public ClaimFlowDbContext CreateDbContext(string[] args)
    {
        // Overwriten by '--connection' or evn variable; fallback is local compose connection string so 'dotnet ef migrations add' works.
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__ClaimsDb")
            ?? "Host=localhost;Port=5432;Database=claimflow;Username=claimflow;Password=dev-only-pw";

        var options = new DbContextOptionsBuilder<ClaimFlowDbContext>() //
            .UseNpgsql(connectionString)
            .Options;

        return new ClaimFlowDbContext(options);
    }
}
