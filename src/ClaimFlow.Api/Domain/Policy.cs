namespace ClaimFlow.Api.Domain;

/// <summary>
/// An insurance contract: who is covered, for what, between which dates, and the
/// money rules (deductible, limit) every claim on it is settled by.
/// </summary>
public sealed class Policy
{
    public Guid Id { get; private init; } = Guid.CreateVersion7();
    public required string PolicyNumber { get; init; }
    public required string HolderName { get; init; }
    public required string HolderUserId { get; init; }
    public ProductLine ProductLine { get; init; }
    public decimal Deductible { get; init; }
    public decimal CoverageLimit { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }

    public bool Covers(DateOnly date) => date >= StartDate && date <= EndDate;

    public decimal EstimatePayout(decimal claimedAmount) => PayoutCalculator.Calculate(claimedAmount, Deductible, CoverageLimit);
}
