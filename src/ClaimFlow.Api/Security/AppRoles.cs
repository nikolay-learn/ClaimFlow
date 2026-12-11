namespace ClaimFlow.Api.Security;

public static class AppRoles
{
    public const string Customer = "customer";
    public const string Adjuster = "adjuster";
}

public static class AuthPolicies
{
    public const string AdjusterOnly = "AdjusterOnly";
}
