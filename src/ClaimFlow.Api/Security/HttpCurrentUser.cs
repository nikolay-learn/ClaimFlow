using System.Security.Claims;

namespace ClaimFlow.Api.Security;

public sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal User => httpContextAccessor.HttpContext?.User ?? throw new InvalidOperationException("No HTTP request in progress.");

    public string Id =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("The signed-in user has no 'sub' claim.");

    public bool IsAdjuster => User.IsInRole(AppRoles.Adjuster);
}
