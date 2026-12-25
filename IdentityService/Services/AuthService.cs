using IdentityService.Data;
using IdentityService.DTOs;
using IdentityService.Models;
using IdentityService.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data;

namespace IdentityService.Services
{
    public class AuthService : IAuthService
    {
        private readonly IdentityDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ITokenService _tokenService;
        private readonly IEmailChallengeService _emailChallengeService;

        public AuthService(IdentityDbContext db, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ITokenService tokenService, IEmailChallengeService emailChallengeService)
        {
            _db = db;
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _emailChallengeService = emailChallengeService;
        }

        // Реєстрація
        public async Task<MessageResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
        {
            await using var transaction = await BeginTransactionAsync(ct);
            var email = request.Email.Trim();
            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                throw new ApiException(409, "Користувач із такою електронною поштою вже існує.");
            }
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                EmailConfirmed = false,
                IsActive = true,
                LockoutEnabled = true
            };
            EnsureSucceeded(await _userManager.CreateAsync(user, request.Password));
            EnsureSucceeded(await _userManager.AddToRoleAsync(user, "Customer"));
            var sent = await _emailChallengeService.SendCodeAsync(user, EmailChallengePurpose.ConfirmEmail, ct);
            if (!sent)
            {
                throw new ApiException(429, "Спробуйте надіслати код пізніше.");
            }
            await transaction.CommitAsync(ct);
            return new MessageResponse("Реєстрація успішна. Код підтвердження буде надіслано на електронну пошту.");
        }

        // Підтвердження електронної пошти
        public async Task<MessageResponse> ConfirmEmailAsync(EmailCodeRequest request, CancellationToken ct = default)
        {
            await using var transaction = await BeginTransactionAsync(ct);
            var user = await _userManager.FindByEmailAsync(request.Email.Trim());
            if (user == null || !user.IsActive || user.EmailConfirmed)
            {
                throw InvalidCode();
            }
            var isValid = await _emailChallengeService.ConsumeCodeAsync(user.Id, EmailChallengePurpose.ConfirmEmail, request.Code, ct);
            if (!isValid)
            {
                await transaction.CommitAsync(ct);
                throw InvalidCode();
            }
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            EnsureSucceeded(await _userManager.ConfirmEmailAsync(user, token));
            await transaction.CommitAsync(ct);
            return new MessageResponse("Електронну пошту успішно підтверджено.");
        }

        // Повторне надсилання коду
        public Task<MessageResponse> ResendCodeAsync(EmailRequest request, CancellationToken ct = default)
        {
            return RequestCodeAsync(request.Email, EmailChallengePurpose.ConfirmEmail, ct);
        }

        // Вхід
        public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            await using var transaction = await BeginTransactionAsync(ct);
            var user = await _userManager.FindByEmailAsync(request.Email.Trim());
            if (user == null || !user.IsActive)
            {
                throw InvalidCredentials();
            }
            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
            if (!result.Succeeded)
            {
                await transaction.CommitAsync(ct);
                throw InvalidCredentials();
            }
            var response = await IssueTokensAsync(user, ct);
            await transaction.CommitAsync(ct);
            return response;
        }

        // Оновлення токенів
        public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default)
        {
            await using var transaction = await BeginTransactionAsync(ct);
            var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);
            var refreshToken = await _db.RefreshTokens.Include(x => x.User).SingleOrDefaultAsync(x => x.TokenHash == tokenHash, ct);
            if (refreshToken == null || refreshToken.RevokedAt != null || refreshToken.ExpiresAt <= DateTime.UtcNow || !refreshToken.User.IsActive || !refreshToken.User.EmailConfirmed)
            {
                throw new ApiException(401, "Недійсний або прострочений токен оновлення.");
            }
            refreshToken.RevokedAt = DateTime.UtcNow;
            var response = await IssueTokensAsync(refreshToken.User, ct);
            await transaction.CommitAsync(ct);
            return response;
        }

        // Вихід з облікового запису
        public async Task LogoutAsync(RefreshTokenRequest request, CancellationToken ct = default)
        {
            await using var transaction = await BeginTransactionAsync(ct);
            var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);
            var refreshToken = await _db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == tokenHash, ct);
            if (refreshToken != null && refreshToken.RevokedAt == null)
            {
                refreshToken.RevokedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync(ct);
            }
            await transaction.CommitAsync(ct);
        }

        // Запит на відновлення пароля
        public Task<MessageResponse> ForgotPasswordAsync(EmailRequest request, CancellationToken ct = default)
        {
            return RequestCodeAsync(request.Email, EmailChallengePurpose.ResetPassword, ct);
        }

        // Скидання пароля
        public async Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
        {
            await using var transaction = await BeginTransactionAsync(ct);
            var user = await _userManager.FindByEmailAsync(request.Email.Trim());
            if (user == null || !user.IsActive || !user.EmailConfirmed)
            {
                throw InvalidCode();
            }
            var isValid = await _emailChallengeService.ConsumeCodeAsync(user.Id, EmailChallengePurpose.ResetPassword, request.Code, ct);
            if (!isValid)
            {
                await transaction.CommitAsync(ct);
                throw InvalidCode();
            }
            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            EnsureSucceeded(await _userManager.ResetPasswordAsync(user, resetToken, request.NewPassword));
            var now = DateTime.UtcNow;
            await _db.RefreshTokens.Where(x => x.UserId == user.Id && x.RevokedAt == null).ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, (DateTime?)now), ct);
            await transaction.CommitAsync(ct);
            return new MessageResponse("Пароль успішно змінено. Увійдіть до облікового запису повторно.");
        }

        // Дані поточного користувача
        public async Task<UserDto> GetMeAsync(Guid userId, CancellationToken ct = default)
        {
            var user = await _db.Users.SingleOrDefaultAsync(x => x.Id == userId, ct);
            if (user == null || !user.IsActive || !user.EmailConfirmed)
            {
                throw new ApiException(401, "Обліковий запис недоступний.");
            }
            var roles = await _userManager.GetRolesAsync(user);
            return UserDtoMapper.ToDto(user, roles);
        }

        // Створення нової пари токенів
        private async Task<AuthResponse> IssueTokensAsync(ApplicationUser user, CancellationToken ct)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var access = _tokenService.CreateAccessToken(user, roles);
            var refresh = _tokenService.CreateRefreshToken(user.Id);
            _db.RefreshTokens.Add(refresh.Entity);
            await _db.SaveChangesAsync(ct);
            return new AuthResponse
            {
                AccessToken = access.AccessToken,
                AccessTokenExpiresAt = access.ExpiresAt,
                RefreshToken = refresh.Token,
                RefreshTokenExpiresAt = refresh.Entity.ExpiresAt,
                User = UserDtoMapper.ToDto(user, roles)
            };
        }

        // Спільна логіка запиту одноразового коду
        private async Task<MessageResponse> RequestCodeAsync(string email, EmailChallengePurpose purpose, CancellationToken ct)
        {
            await using var transaction = await BeginTransactionAsync(ct);
            var user = await _userManager.FindByEmailAsync(email.Trim());
            if (user != null && user.IsActive)
            {
                var canSend = purpose == EmailChallengePurpose.ConfirmEmail ? !user.EmailConfirmed : user.EmailConfirmed;
                if (canSend)
                {
                    await _emailChallengeService.SendCodeAsync(user, purpose, ct);
                }
            }
            await transaction.CommitAsync(ct);
            return new MessageResponse("Якщо запит дозволено, код буде надіслано на електронну пошту.");
        }

        // Початок транзакції
        private Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct)
        {
            return _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        }

        // Перевірка результатів ASP.NET Identity
        private static void EnsureSucceeded(IdentityResult result)
        {
            if (result.Succeeded)
                return;
            if (result.Errors.Any(x => x.Code == "DuplicateEmail" || x.Code == "DuplicateUserName"))
            {
                throw new ApiException(409, "Користувач із такою електронною поштою вже існує.");
            }
            if (result.Errors.Any(x => x.Code == "ConcurrencyFailure"))
            {
                throw new ApiException(409, "Дані було змінено. Повторіть операцію.");
            }
            throw new ApiException(400, string.Join(" ", result.Errors.Select(x => x.Description)));
        }

        private static ApiException InvalidCredentials()
        {
            return new ApiException(401, "Неправильна електронна пошта або пароль, або обліковий запис недоступний.");
        }

        private static ApiException InvalidCode()
        {
            return new ApiException(400, "Некоректний або прострочений код підтвердження.");
        }
    }
}