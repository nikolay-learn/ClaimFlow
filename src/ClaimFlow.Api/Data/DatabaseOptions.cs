namespace ClaimFlow.Api.Data;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public bool MigrateOnStartup { get; init; }
    public bool SeedSampleData { get; init; }
}
