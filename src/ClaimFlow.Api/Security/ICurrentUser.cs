namespace ClaimFlow.Api.Security;

public interface ICurrentUser
{
    string Id { get; }
    bool IsAdjuster { get; }
}
