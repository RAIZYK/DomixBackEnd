using Domix.Contracts.Messages;
using Domix.Contracts.Security;
using IdentityService.Data;
using IdentityService.Models;
using IdentityService.Services.Interfaces;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace IdentityService.Services
{
    public class EmailChallengeService : IEmailChallengeService
    {
        private readonly IdentityDbContext _db;
        private readonly IConfiguration _configuration;
        private readonly ISendEndpointProvider _sendEndpointProvider;

        public EmailChallengeService(IdentityDbContext db, IConfiguration configuration, ISendEndpointProvider sendEndpointProvider)
        {
            _db = db;
            _configuration = configuration;
            _sendEndpointProvider = sendEndpointProvider;
        }

        public async Task<bool> SendCodeAsync(ApplicationUser user, EmailChallengePurpose purpose, CancellationToken cancellationToken = default)
        {
            EnsureTransaction();
            var now = DateTime.UtcNow;
            var resendDelay = _configuration.GetValue<int>("EmailChallenge:ResendDelaySeconds");
            var lifetime = _configuration.GetValue<int>("EmailChallenge:CodeLifetimeMinutes");
            var previous = await _db.EmailChallenges
                .Where(x => x.UserId == user.Id && x.Purpose == purpose)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
            if (previous != null)
            {
                if (previous.CreatedAt.AddSeconds(resendDelay) > now)
                {
                    return false;
                }
                if (previous.UsedAt == null)
                {
                    previous.UsedAt = now;
                    await _db.SaveChangesAsync(cancellationToken);
                }
            }
            var code = RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6", CultureInfo.InvariantCulture);
            var challenge = new EmailChallenge
            {
                UserId = user.Id,
                Purpose = purpose,
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(lifetime),
                Attempts = 0
            };
            challenge.CodeHash = Convert.ToHexString(CalculateCodeHash(challenge, code));
            _db.EmailChallenges.Add(challenge);
            var deliveryKey = _configuration["EmailChallenge:DeliveryKey"] ?? throw new InvalidOperationException("Не налаштовано ключ шифрування коду.");
            var protectedCode = EmailCodeProtection.Encrypt(code, deliveryKey, challenge.Id, user.Email!, purpose.ToString());
            var message = new EmailCodeRequested(challenge.Id, user.Email!, purpose.ToString(), protectedCode, challenge.ExpiresAt);
            var endpoint = await _sendEndpointProvider.GetSendEndpoint(new Uri("queue:email-codes"));
            await endpoint.Send(message, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> ConsumeCodeAsync(Guid userId, EmailChallengePurpose purpose, string code, CancellationToken cancellationToken = default)
        {
            EnsureTransaction();
            var now = DateTime.UtcNow;
            var maxAttempts = _configuration.GetValue<int>("EmailChallenge:MaxAttempts");
            var challenge = await _db.EmailChallenges.SingleOrDefaultAsync(x => x.UserId == userId && x.Purpose == purpose && x.UsedAt == null, cancellationToken);
            if (challenge == null || challenge.ExpiresAt <= now || challenge.Attempts >= maxAttempts)
            {
                return false;
            }
            var actualHash = CalculateCodeHash(challenge, code);
            var storedHash = Convert.FromHexString(challenge.CodeHash);
            var isValid = CryptographicOperations.FixedTimeEquals(actualHash, storedHash);
            if (!isValid)
            {
                challenge.Attempts++;
                if (challenge.Attempts >= maxAttempts)
                {
                    challenge.UsedAt = now;
                }
                await _db.SaveChangesAsync(cancellationToken);
                return false;
            }
            challenge.UsedAt = now;
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        private byte[] CalculateCodeHash(EmailChallenge challenge, string code)
        {
            var secret = _configuration["EmailChallenge:HmacKey"] ?? throw new InvalidOperationException("Не налаштовано ключ перевірки коду.");
            var key = Convert.FromBase64String(secret);
            var data = Encoding.UTF8.GetBytes($"{challenge.Id:N}:{challenge.UserId:N}:" + $"{(int)challenge.Purpose}:{code}");
            return HMACSHA256.HashData(key, data);
        }

        private void EnsureTransaction()
        {
            if (_db.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException("Операція потребує транзакції бази даних.");
            }
        }
    }
}