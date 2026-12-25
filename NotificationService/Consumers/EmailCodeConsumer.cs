using Domix.Contracts.Messages;
using Domix.Contracts.Security;
using MassTransit;
using NotificationService.Services.Interfaces;

namespace NotificationService.Consumers
{
    public class EmailCodeConsumer : IConsumer<EmailCodeRequested>
    {
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailCodeConsumer> _logger;

        public EmailCodeConsumer(IEmailService emailService, IConfiguration configuration, ILogger<EmailCodeConsumer> logger)
        {
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<EmailCodeRequested> context)
        {
            var message = context.Message;
            if (message.ExpiresAt <= DateTime.UtcNow)
            {
                _logger.LogInformation("Строк дії коду {ChallengeId} минув.", message.ChallengeId);
                return;
            }
            var deliveryKey = _configuration["EmailChallenge:DeliveryKey"]!;
            var code = EmailCodeProtection.Decrypt(message, deliveryKey);
            string subject;
            string body;
            switch (message.Purpose)
            {
                case "ConfirmEmail":
                    subject = "Domix — підтвердження електронної пошти";
                    body = $"""
                        Вітаємо в Domix!

                        Ваш код підтвердження електронної пошти:

                        {code}

                        Код дійсний протягом 10 хвилин з моменту його створення.
                        Нікому не повідомляйте цей код.

                        Якщо ви не реєструвалися на Domix,
                        проігноруйте цей лист.

                        З повагою,
                        Команда Domix
                        """;
                    break;

                case "ResetPassword":
                    subject = "Domix — відновлення пароля";
                    body = $"""
                        Вітаємо!

                        Ваш код для відновлення пароля:

                        {code}

                        Код дійсний протягом 10 хвилин з моменту його створення.
                        Нікому не повідомляйте цей код.

                        Якщо ви не запитували відновлення пароля,
                        проігноруйте цей лист.

                        З повагою,
                        Команда Domix
                        """;
                    break;

                default:
                    throw new ArgumentException(
                        "Невідоме призначення коду.");
            }
            await _emailService.SendAsync(message.Email, subject, body, context.CancellationToken);
            _logger.LogInformation("Лист з кодом {ChallengeId} надіслано.", message.ChallengeId);
        }
    }
}