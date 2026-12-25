using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using IdentityService.DTOs;
using IdentityService.Models;
using IdentityService.Services.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace IdentityService.Services
{
    public class ProfileService : IProfileService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly Cloudinary _cloudinary;
        private readonly ILogger<ProfileService> _logger;

        public ProfileService(UserManager<ApplicationUser> userManager, Cloudinary cloudinary, ILogger<ProfileService> logger)
        {
            _userManager = userManager;
            _cloudinary = cloudinary;
            _logger = logger;
        }

        // Редагування профілю
        public async Task<UserDto> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default)
        {
            var user = await GetActiveUserAsync(userId);
            user.FirstName = request.FirstName.Trim();
            user.LastName = request.LastName.Trim();
            var phone = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
            if (user.PhoneNumber != phone)
            {
                user.PhoneNumber = phone;
                user.PhoneNumberConfirmed = false;
            }
            EnsureSucceeded(await _userManager.UpdateAsync(user));
            return await MapUserAsync(user);
        }

        // Завантаження або заміна аватарки
        public async Task<UserDto> UploadAvatarAsync(Guid userId, IFormFile avatar, CancellationToken ct = default)
        {
            var extension = await ValidateAvatarAsync(avatar, ct);
            var user = await GetActiveUserAsync(userId);
            var oldPublicId = user.AvatarPublicId;
            var newPublicId = $"domix/avatars/{userId:N}/{Guid.NewGuid():N}";
            ImageUploadResult result;
            try
            {
                using var stream = avatar.OpenReadStream();
                var uploadParams = new ImageUploadParams
                {
                    File = new FileDescription($"avatar{extension}", stream),
                    PublicId = newPublicId,
                    Overwrite = false,
                    Transformation = new Transformation().Width(512).Height(512).Crop("limit")
                };
                result = await _cloudinary.UploadAsync(uploadParams);
                if (result.Error != null || result.SecureUrl == null || string.IsNullOrWhiteSpace(result.PublicId))
                {
                    throw new ApiException(502, "Не вдалося завантажити зображення.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Помилка завантаження аватарки.");
                await TryDeleteImageAsync(newPublicId);
                throw new ApiException(502, "Не вдалося завантажити зображення.");
            }
            user.AvatarUrl = result.SecureUrl.AbsoluteUri;
            user.AvatarPublicId = result.PublicId;
            try
            {
                EnsureSucceeded(await _userManager.UpdateAsync(user));
            }
            catch
            {
                await TryDeleteImageAsync(result.PublicId);
                throw;
            }
            await TryDeleteImageAsync(oldPublicId);
            return await MapUserAsync(user);
        }

        // Видалення аватарки
        public async Task<UserDto> RemoveAvatarAsync(Guid userId, CancellationToken ct = default)
        {
            var user = await GetActiveUserAsync(userId);
            var publicId = user.AvatarPublicId;
            user.AvatarUrl = null;
            user.AvatarPublicId = null;
            EnsureSucceeded(await _userManager.UpdateAsync(user));
            await TryDeleteImageAsync(publicId);
            return await MapUserAsync(user);
        }

        // Отримання ролі продавця
        public async Task<UserDto> BecomeSellerAsync(Guid userId, CancellationToken ct = default)
        {
            var user = await GetActiveUserAsync(userId);
            if (!await _userManager.IsInRoleAsync(user, "Customer"))
            {
                throw new ApiException(403, "Ця дія доступна лише покупцям.");
            }
            if (!await _userManager.IsInRoleAsync(user, "Seller"))
            {
                EnsureSucceeded(await _userManager.AddToRoleAsync(user, "Seller"));
            }
            return await MapUserAsync(user);
        }

        private async Task<ApplicationUser> GetActiveUserAsync(Guid userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || !user.IsActive || !user.EmailConfirmed)
            {
                throw new ApiException(401, "Обліковий запис недоступний.");
            }
            return user;
        }

        private async Task<UserDto> MapUserAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            return UserDtoMapper.ToDto(user, roles);
        }

        private async Task TryDeleteImageAsync(string? publicId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
                return;
            try
            {
                var result = await _cloudinary.DestroyAsync(
                    new DeletionParams(publicId)
                    {
                        ResourceType = ResourceType.Image,
                        Invalidate = true
                    });
                if (result.Result != "ok" && result.Result != "not found")
                {
                    _logger.LogWarning("Не вдалося видалити зображення {PublicId}.",
                        publicId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Помилка видалення зображення {PublicId}.", publicId);
            }
        }

        private static async Task<string> ValidateAvatarAsync(IFormFile file, CancellationToken ct)
        {
            if (file == null || file.Length < 12)
            {
                throw new ApiException(400, "Некоректне зображення.");
            }
            if (file.Length > 5 * 1024 * 1024)
            {
                throw new ApiException(400, "Розмір зображення не повинен перевищувати 5 МБ.");
            }
            using var stream = file.OpenReadStream();
            var header = new byte[12];
            await stream.ReadExactlyAsync(header, ct);
            // JPEG
            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            {
                return ".jpg";
            }
            // PNG
            if (header.AsSpan(0, 8).SequenceEqual(
                new byte[]
                {
                    0x89, 0x50, 0x4E, 0x47,
                    0x0D, 0x0A, 0x1A, 0x0A
                }))
            {
                return ".png";
            }
            // WEBP
            if (header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            {
                return ".webp";
            }

            throw new ApiException(400, "Дозволені формати: JPEG, PNG та WEBP.");
        }

        private static void EnsureSucceeded(IdentityResult result)
        {
            if (result.Succeeded)
                return;
            if (result.Errors.Any(x => x.Code == "ConcurrencyFailure"))
            {
                throw new ApiException(409, "Дані було змінено. Повторіть операцію.");
            }
            throw new ApiException(400, string.Join(" ", result.Errors.Select(x => x.Description)));
        }
    }
}