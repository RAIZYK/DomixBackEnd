using IdentityService.Models;

namespace IdentityService.Services.Interfaces
{
    public interface ITokenService
    {
        (string AccessToken, DateTime ExpiresAt) CreateAccessToken(ApplicationUser user, IList<string> roles);
        (string Token, RefreshToken Entity) CreateRefreshToken(Guid userId);
        string HashRefreshToken(string token);
        string GetTokenVersion(ApplicationUser user);
    }
}