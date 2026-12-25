using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using NotificationService.Services.Interfaces;

namespace NotificationService.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendAsync(string email, string subject, string body, CancellationToken cancellationToken = default)
        {
            var username = _configuration["Smtp:Username"]!;
            var password = _configuration["Smtp:Password"]!;
            var senderName = _configuration["Smtp:SenderName"]!;
            var host = _configuration["Smtp:Host"]!;
            var port = _configuration.GetValue<int>("Smtp:Port");
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(senderName, username));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = subject;
            message.Body = new TextPart("plain")
            {
                Text = body
            };
            using var client = new SmtpClient();
            client.Timeout = 20000;
            await client.ConnectAsync(host, port, SecureSocketOptions.StartTls, cancellationToken);
            await client.AuthenticateAsync(username, password, cancellationToken);
            await client.SendAsync(message, cancellationToken);
            try
            {
                await client.DisconnectAsync(true, cancellationToken);
            }
            catch (Exception)
            {
                _logger.LogWarning("Лист надіслано, але не вдалося коректно завершити SMTP-з'єднання.");
            }
        }
    }
}