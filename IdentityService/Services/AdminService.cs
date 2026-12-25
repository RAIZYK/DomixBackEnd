using IdentityService.Data;
using IdentityService.DTOs;
using IdentityService.Models;
using IdentityService.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace IdentityService.Services
{
    public class AdminService : IAdminService
    {
        private readonly IdentityDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminService(IdentityDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // Перегляд усіх користувачів
        public async Task<PagedResponse<UserDto>> GetUsersAsync(int page, int pageSize, string? search, bool? isActive, CancellationToken ct = default)
        {
            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                throw new ApiException(400, "Некоректні параметри пагінації.");
            }
            var query = _db.Users.AsNoTracking();
            if (isActive.HasValue)
            {
                query = query.Where(x => x.IsActive == isActive.Value);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(x => x.FirstName.Contains(term) || x.LastName.Contains(term) || x.Email!.Contains(term));
            }
            var totalCount = await query.CountAsync(ct);
            var offset = (long)(page - 1) * pageSize;
            if (offset >= totalCount)
            {
                return new PagedResponse<UserDto>
                {
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = totalCount
                };
            }
            var users = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Skip((int)offset)
                .Take(pageSize)
                .ToListAsync(ct);
            var userIds = users.Select(x => x.Id).ToArray();
            var userRoles = await (
                from ur in _db.UserRoles.AsNoTracking()
                join role in _db.Roles.AsNoTracking()
                    on ur.RoleId equals role.Id
                where userIds.Contains(ur.UserId)
                select new
                {
                    ur.UserId,
                    RoleName = role.Name!
                }
            ).ToListAsync(ct);
            var rolesLookup = userRoles.ToLookup(x => x.UserId, x => x.RoleName);
            return new PagedResponse<UserDto>
            {
                Items = users.Select(user => UserDtoMapper.ToDto(user, rolesLookup[user.Id])).ToArray(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        // Перегляд конкретного користувача
        public async Task<UserDto> GetUserAsync(Guid userId, CancellationToken ct = default)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new ApiException(404, "Користувача не знайдено.");
            }
            var roles = await _userManager.GetRolesAsync(user);
            return UserDtoMapper.ToDto(user, roles);
        }

        // Блокування та розблокування
        public async Task<UserDto> SetActiveAsync(Guid adminId, Guid userId, bool isActive, CancellationToken ct = default)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var admin = await _userManager.FindByIdAsync(adminId.ToString());
            if (admin == null || !admin.IsActive || !admin.EmailConfirmed || !await _userManager.IsInRoleAsync(admin, "Admin"))
            {
                throw new ApiException(403, "Недостатньо прав для виконання цієї операції.");
            }
            if (adminId == userId && !isActive)
            {
                throw new ApiException(400, "Ви не можете заблокувати власний обліковий запис.");
            }
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new ApiException(404, "Користувача не знайдено.");
            }
            if (user.IsActive != isActive)
            {
                user.IsActive = isActive;
                // Анулювання старих Access Tokens
                var result = await _userManager.UpdateSecurityStampAsync(user);
                if (!result.Succeeded)
                {
                    throw new ApiException(409, "Не вдалося змінити стан користувача. Повторіть операцію.");
                }
                if (!isActive)
                {
                    var now = DateTime.UtcNow;
                    // Анулювання всіх Refresh Tokens
                    await _db.RefreshTokens
                        .Where(x => x.UserId == userId && x.RevokedAt == null)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.RevokedAt, (DateTime?)now), ct);
                    // Анулювання невикористаних кодів
                    await _db.EmailChallenges
                        .Where(x => x.UserId == userId && x.UsedAt == null)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.UsedAt, (DateTime?)now), ct);
                }
            }
            var roles = await _userManager.GetRolesAsync(user);
            var response = UserDtoMapper.ToDto(user, roles);
            await transaction.CommitAsync(ct);
            return response;
        }
    }
}