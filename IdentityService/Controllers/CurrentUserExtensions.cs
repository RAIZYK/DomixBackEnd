using IdentityService.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace IdentityService.Controllers
{
    public static class CurrentUserExtensions
    {
        public static Guid GetUserId(this ClaimsPrincipal user)
        {
            var id = user.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!Guid.TryParse(id, out var userId))
            {
                throw new ApiException(401, "Не вдалося визначити користувача.");
            }
            return userId;
        }
    }
}