namespace Domix.Contracts.Messages
{
    public record EmailCodeRequested(
        Guid ChallengeId,
        string Email,
        string Purpose,
        string ProtectedCode,
        DateTime ExpiresAt
    );
}