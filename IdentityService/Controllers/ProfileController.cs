using IdentityService.DTOs;
using IdentityService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/profile")]
    public class ProfileController : ControllerBase
    {
        private readonly IProfileService _profileService;

        public ProfileController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        [HttpPut]
        public async Task<IActionResult> Update(UpdateProfileRequest request, CancellationToken ct)
        {
            return Ok(await _profileService.UpdateAsync(User.GetUserId(), request, ct));
        }

        [HttpPost("avatar")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UploadAvatar([FromForm] UploadAvatarRequest request, CancellationToken ct)
        {
            return Ok(await _profileService.UploadAvatarAsync(User.GetUserId(), request.Avatar, ct));
        }

        [HttpDelete("avatar")]
        public async Task<IActionResult> RemoveAvatar(CancellationToken ct)
        {
            return Ok(await _profileService.RemoveAvatarAsync(User.GetUserId(), ct));
        }

        [HttpPost("become-seller")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> BecomeSeller(CancellationToken ct)
        {
            return Ok(await _profileService.BecomeSellerAsync(User.GetUserId(), ct));
        }
    }
}