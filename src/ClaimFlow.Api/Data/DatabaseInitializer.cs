using Microsoft.CodeAnalysis.Options;
using Microsoft.EntityFrameworkCore;

namespace ClaimFlow.Api.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        DatabaseOptions options,
        CancellationToken cancellationToken = default
    )
    {
        if (!options.MigrateOnStartup && !options.SeedSampleData)
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ClaimFlowDbContext>();

        if (options.MigrateOnStartup)
        {
            await db.Database.MigrateAsync(cancellationToken);
        }

        if (options.SeedSampleData)
        {
            if (scope.ServiceProvider.GetRequiredService<IHostEnvironment>().IsProduction())
            {
                throw new InvalidOperationException("Sample data is never seeded in Production.");
            }

            await SeedAsync(db, cancellationToken);
        }
    }

    private static async Task SeedAsync(ClaimFlowDbContext db, CancellationToken cancellationToken = default)
    {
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
