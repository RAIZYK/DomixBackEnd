using IdentityService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers
{
    [ApiController]
    [Authorize(Roles = "Admin")]
    [Route("api/admin")]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] bool? isActive = null, CancellationToken ct = default)
        {
            return Ok(await _adminService.GetUsersAsync(page, pageSize, search, isActive, ct));
        }

        [HttpGet("users/{id:guid}")]
        public async Task<IActionResult> GetUser(Guid id, CancellationToken ct)
        {
            return Ok(await _adminService.GetUserAsync(id, ct));
        }

        [HttpPatch("users/{id:guid}/block")]
        public async Task<IActionResult> Block(Guid id, CancellationToken ct)
        {
            return Ok(await _adminService.SetActiveAsync(User.GetUserId(), id, false, ct));
        }

        [HttpPatch("users/{id:guid}/unblock")]
        public async Task<IActionResult> Unblock(Guid id, CancellationToken ct)
        {
            return Ok(await _adminService.SetActiveAsync(User.GetUserId(), id, true, ct));
        }
    }
}
