namespace ClaimFlow.Api.Domain;

public sealed class ClaimEvent
{
    public Guid Id { get; private init; } = Guid.CreateVersion7();

    public Guid ClaimId { get; private init; }

    public ClaimStatus FromStatus { get; private init; }
    public ClaimStatus ToStatus { get; private init; }
    public string ActorId { get; private init; } = "";
    public string? Note { get; private init; }
    public DateTimeOffset At { get; private init; } = DateTimeOffset.UtcNow;

    // Only Claim creates events internally, so status change can't happen without it.
    internal static ClaimEvent Create(Guid claimId, ClaimStatus from, ClaimStatus to, string actorId, string? note) =>
        new()
        {
            ClaimId = claimId,
            FromStatus = from,
            ToStatus = to,
            ActorId = actorId,
            Note = note,
        };

    // EF creates via this constructor
    private ClaimEvent() { }
}
