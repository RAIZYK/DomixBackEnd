using IdentityService.DTOs;
using IdentityService.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace IdentityService.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [Authorize]
    [EnableRateLimiting("auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
        {
            var result = await _authService.RegisterAsync(request, ct);
            return StatusCode(201, result);
        }

        [HttpPost("confirm-email")]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(EmailCodeRequest request, CancellationToken ct)
        {
            return Ok(await _authService.ConfirmEmailAsync(request, ct));
        }

        [HttpPost("resend-code")]
        [AllowAnonymous]
        public async Task<IActionResult> ResendCode(EmailRequest request, CancellationToken ct)
        {
            return Ok(await _authService.ResendCodeAsync(request, ct));
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
        {
            return Ok(await _authService.LoginAsync(request, ct));
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> Refresh(RefreshTokenRequest request, CancellationToken ct)
        {
            return Ok(await _authService.RefreshAsync(request, ct));
        }

        [HttpPost("logout")]
        [AllowAnonymous]
        public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken ct)
        {
            await _authService.LogoutAsync(request, ct);
            return NoContent();
        }

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword(EmailRequest request, CancellationToken ct)
        {
            return Ok(await _authService.ForgotPasswordAsync(request, ct));
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
        {
            return Ok(await _authService.ResetPasswordAsync(request, ct));
        }

        [HttpGet("me")]
        [DisableRateLimiting]
        public async Task<IActionResult> GetMe(CancellationToken ct)
        {
            return Ok(await _authService.GetMeAsync(User.GetUserId(), ct));
        }
    }
}