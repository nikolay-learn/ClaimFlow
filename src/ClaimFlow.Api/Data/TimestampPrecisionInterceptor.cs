using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Query.Internal;

namespace ClaimFlow.Api.Data;

// PostgreSQL stores timestamps in microseconds; while .NET keeps information in nano seconds.
// This creates an issue when sen
public sealed class TimestampPrecisionInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Round(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        Round(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void Round(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
            {
                return;
            }

            foreach (var property in entry.Properties)
            {
                object? rounded = property.CurrentValue switch
                {
                    DateTimeOffset value => value.AddTicks(-(value.Ticks % TimeSpan.TicksPerMicrosecond)),
                    DateTime value => value.AddTicks(-(value.Ticks % TimeSpan.TicksPerMicrosecond)),
                    _ => null,
                };

                // Write only what changed, so untoched fields are not marked as modified
                if (rounded is not null && !rounded.Equals(property.CurrentValue))
                {
                    property.CurrentValue = rounded;
                }
            }

            // TODO: add support for ComplexProperties and ComplexCollections, which also have nested Properties, ComplexProperties and ComplexCollections
        }
    }
}
