using IdentityService.DTOs;

namespace IdentityService.Services.Interfaces
{
    public interface IProfileService
    {
        Task<UserDto> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default);
        Task<UserDto> UploadAvatarAsync(Guid userId, IFormFile avatar, CancellationToken ct = default);
        Task<UserDto> RemoveAvatarAsync(Guid userId, CancellationToken ct = default);
        Task<UserDto> BecomeSellerAsync(Guid userId, CancellationToken ct = default);
    }
}