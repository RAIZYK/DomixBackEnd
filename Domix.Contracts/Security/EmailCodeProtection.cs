using Domix.Contracts.Messages;
using System.Security.Cryptography;
using System.Text;

namespace Domix.Contracts.Security
{
    public static class EmailCodeProtection
    {
        public static string Encrypt(string code, string key, Guid challengeId, string email, string purpose)
        {
            var keyBytes = Convert.FromBase64String(key);
            var nonce = RandomNumberGenerator.GetBytes(12);
            var plaintext = Encoding.UTF8.GetBytes(code);
            var ciphertext = new byte[plaintext.Length];
            var tag = new byte[16];
            using var aes = new AesGcm(keyBytes, 16);
            aes.Encrypt(nonce, plaintext, ciphertext, tag, GetAssociatedData(challengeId, email, purpose));
            return Convert.ToBase64String(nonce.Concat(tag).Concat(ciphertext).ToArray());
        }

        public static string Decrypt(EmailCodeRequested message, string key)
        {
            var keyBytes = Convert.FromBase64String(key);
            var payload = Convert.FromBase64String(message.ProtectedCode);
            if (payload.Length != 34)
            {
                throw new CryptographicException("Некоректний зашифрований код.");
            }
            var plaintext = new byte[6];
            using var aes = new AesGcm(keyBytes, 16);
            aes.Decrypt(
                payload.AsSpan(0, 12),
                payload.AsSpan(28),
                payload.AsSpan(12, 16),
                plaintext,
                GetAssociatedData(message.ChallengeId, message.Email, message.Purpose));
            return Encoding.UTF8.GetString(plaintext);
        }

        private static byte[] GetAssociatedData(Guid challengeId, string email, string purpose)
        {
            return Encoding.UTF8.GetBytes($"{challengeId:N}|{email}|{purpose}");
        }
    }
}