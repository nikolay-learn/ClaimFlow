using ClaimFlow.Api.Domain;

namespace ClaimFlow.Api.Security;

public static class AccessRules
{
    public static bool IsOwner(this ICurrentUser user, Claim claim) => claim.SubmittedBy == user.Id;

    public static bool CanSee(this ICurrentUser user, Claim claim) => user.IsAdjuster || user.IsOwner(claim);

    public static bool CanUse(this ICurrentUser user, Policy policy) => user.IsAdjuster || policy.HolderUserId == user.Id;
}
