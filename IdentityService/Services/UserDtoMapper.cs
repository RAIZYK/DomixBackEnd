using IdentityService.DTOs;
using IdentityService.Models;

namespace IdentityService.Services
{
    public static class UserDtoMapper
    {
        public static UserDto ToDto(ApplicationUser user, IEnumerable<string> roles)
        {
            return new UserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email!,
                PhoneNumber = user.PhoneNumber,
                AvatarUrl = user.AvatarUrl,
                EmailConfirmed = user.EmailConfirmed,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                Roles = roles.ToArray()
            };
        }
    }
}
