using IdentityService.DTOs;

namespace IdentityService.Services.Interfaces
{
    public interface IAuthService
    {
        Task<MessageResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
        Task<MessageResponse> ConfirmEmailAsync(EmailCodeRequest request, CancellationToken ct = default);
        Task<MessageResponse> ResendCodeAsync(EmailRequest request, CancellationToken ct = default);
        Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
        Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default);
        Task LogoutAsync(RefreshTokenRequest request, CancellationToken ct = default);
        Task<MessageResponse> ForgotPasswordAsync(EmailRequest request, CancellationToken ct = default);
        Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);
        Task<UserDto> GetMeAsync(Guid userId, CancellationToken ct = default);
    }
}
