using IdentityService.DTOs;

namespace IdentityService.Services.Interfaces
{
    public interface IAdminService
    {
        Task<PagedResponse<UserDto>> GetUsersAsync(int page, int pageSize, string? search, bool? isActive, CancellationToken ct = default);
        Task<UserDto> GetUserAsync(Guid userId, CancellationToken ct = default);
        Task<UserDto> SetActiveAsync(Guid adminId, Guid userId, bool isActive, CancellationToken ct = default);
    }
}