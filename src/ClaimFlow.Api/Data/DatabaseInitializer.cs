using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Data;

public static class DatabaseInitializer
{
    public static async Task MigrateAndSeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimFlowDbContext>();

        await db.Database.MigrateAsync(cancellationToken);

        if (!await db.Policies.AnyAsync(cancellationToken))
        {
            db.Policies.AddRange(SeedData.Policies());
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Claims.AnyAsync(cancellationToken))
        {
            db.Claims.AddRange(SeedData.Claims());
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
