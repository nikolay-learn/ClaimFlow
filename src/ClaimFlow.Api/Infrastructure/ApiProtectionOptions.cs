using System.ComponentModel.DataAnnotations;

namespace ClaimFlow.Api.Infrastructure;

public sealed class ApiProtectionOptions
{
    public const string SectionName = "ApiProtection";

    [Range(1, 100_000)]
    public int PermitLimit { get; init; } = 100;

    [Range(1, 3600)]
    public int WindowSeconds { get; init; } = 60;

    public PermitLimitOptions CreateClaim { get; init; } = new PermitLimitOptions();

    /// <summary>Browser origins (frontends) allowed to call the Api. Empty: none</summary>
    public string[] AllowedOrigins { get; init; } = [];
}

public sealed class PermitLimitOptions
{
    [Range(1, 100_000)]
    public int PermitLimit { get; init; } = 100;

    [Range(1, 3600)]
    public int WindowSeconds { get; init; } = 60;
}
