namespace ClaimFlow.Api.Domain;

/// <summary>
/// An insurance claim: a customer asks to be paid for a loss covered by a policy.
/// The class protects its own rules: status can only change through methods.
/// </summary>
public sealed class Claim
{
    public Guid Id { get; private init; } = Guid.CreateVersion7();

    public required string PolicyNumber { get; init; }
    public required string LossDescription { get; init; }
    public decimal ClaimedAmount { get; init; }
    public DateOnly IncidentDate { get; init; }
    public ClaimStatus Status { get; private set; } = ClaimStatus.Submitted;

    public string? ReviewerNote { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PaidAt { get; private set; }
    public required string SubmittedBy { get; init; }

    private readonly List<ClaimEvent> _history = [];
    public IReadOnlyList<ClaimEvent> History => _history;

    public void StartReview(string reviewerId)
    {
        EnsureStatus(ClaimStatus.Submitted);
        ChangeStatus(ClaimStatus.InReview, reviewerId, note: null);
    }

    public void Approve(string reviewerId, string? note)
    {
        EnsureStatus(ClaimStatus.Submitted, ClaimStatus.InReview);
        ChangeStatus(ClaimStatus.Approved, reviewerId, note);
        ReviewerNote = note;
    }

    public void Reject(string reviewerId, string note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            throw new ArgumentException("A rejection must explain why", nameof(note));
        }

        EnsureStatus(ClaimStatus.Submitted, ClaimStatus.InReview);
        ChangeStatus(ClaimStatus.Rejected, reviewerId, note);
        ReviewerNote = note;
    }

    public void Withdraw(string actorId, string? note)
    {
        EnsureStatus(ClaimStatus.Submitted);
        ChangeStatus(ClaimStatus.Withdrawn, actorId, note);
        ReviewerNote = note;
    }

    public void MarkPaid(string actorId)
    {
        EnsureStatus(ClaimStatus.Approved);
        ChangeStatus(ClaimStatus.Paid, actorId, note: null);
        PaidAt = DateTimeOffset.UtcNow;
    }

    public void Delete(string actorId, string? note)
    {
        EnsureStatus(ClaimStatus.Submitted, ClaimStatus.InReview);
        ChangeStatus(ClaimStatus.Deleted, actorId, note);
    }

    private void EnsureStatus(params ClaimStatus[] allowed)
    {
        if (!allowed.Contains(Status))
        {
            throw new ClaimRuleViolationException($"Claim {Id} is {Status}; this action needs {string.Join(" or ", allowed)}");
        }
    }

    private void ChangeStatus(ClaimStatus to, string actorId, string? note)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId, nameof(actorId));
        _history.Add(ClaimEvent.Create(Id, Status, to, actorId, note));
        Status = to;
    }
}
