using IdentityService.Models;

namespace IdentityService.Services.Interfaces
{
    public interface IEmailChallengeService
    {
        Task<bool> SendCodeAsync(ApplicationUser user, EmailChallengePurpose purpose, CancellationToken cancellationToken = default);
        Task<bool> ConsumeCodeAsync(Guid userId, EmailChallengePurpose purpose, string code, CancellationToken cancellationToken = default);
    }
}