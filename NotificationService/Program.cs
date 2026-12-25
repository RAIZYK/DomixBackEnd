using MassTransit;
using NotificationService.Consumers;
using NotificationService.Services;
using NotificationService.Services.Interfaces;
using System.Security.Cryptography;

var builder = Host.CreateApplicationBuilder(args);

string Required(string key)
{
    var value = builder.Configuration[key];
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"Не налаштовано параметр {key}.");
    }
    return value;
}

// Configuration validation
var deliveryKey = Required("EmailChallenge:DeliveryKey");

if (Convert.FromBase64String(deliveryKey).Length != 32)
{
    throw new InvalidOperationException("Некоректний ключ шифрування кодів.");
}

Required("Smtp:Host");
Required("Smtp:Username");
Required("Smtp:Password");
Required("Smtp:SenderName");

var smtpPort = builder.Configuration.GetValue<int>("Smtp:Port");

if (smtpPort < 1 || smtpPort > 65535)
{
    throw new InvalidOperationException("Некоректний порт SMTP.");
}

// Services
builder.Services.AddScoped<IEmailService, EmailService>();

// MassTransit and RabbitMQ

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<EmailCodeConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(
            Required("RabbitMQ:Host"),
            Required("RabbitMQ:VirtualHost"),
            host =>
            {
                host.Username(
                    Required("RabbitMQ:Username"));

                host.Password(
                    Required("RabbitMQ:Password"));
            });

        cfg.ReceiveEndpoint("email-codes", endpoint =>
        {
            endpoint.PrefetchCount = 4;
            endpoint.ConcurrentMessageLimit = 2;

            endpoint.ConfigureConsumeTopology = false;

            endpoint.UseMessageRetry(retry =>
            {
                retry.Ignore<CryptographicException>();
                retry.Ignore<ArgumentException>();

                retry.Interval(
                    3,
                    TimeSpan.FromSeconds(10));
            });

            endpoint.ConfigureConsumer<EmailCodeConsumer>(
                context);
        });
    });
});

var host = builder.Build();

await host.RunAsync();