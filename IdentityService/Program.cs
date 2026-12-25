using CloudinaryDotNet;
using IdentityService.Data;
using IdentityService.DTOs;
using IdentityService.Models;
using IdentityService.Services;
using IdentityService.Services.Interfaces;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

string Required(string key)
{
    var value = builder.Configuration[key];

    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException(
            $"Не налаштовано параметр {key}.");
    }

    return value;
}

// Database
builder.Services.AddDbContext<IdentityDbContext>(options => options.UseSqlServer(Required("ConnectionStrings:DefaultConnection")));

// ASP.NET Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.SignIn.RequireConfirmedEmail = true;
    options.SignIn.RequireConfirmedPhoneNumber = false;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<IdentityDbContext>()
.AddErrorDescriber<UkrainianIdentityErrorDescriber>()
.AddDefaultTokenProviders();

// Services
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IEmailChallengeService, EmailChallengeService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IAdminService, AdminService>();

// Cloudinary
builder.Services.AddSingleton<Cloudinary>(_ =>
{
    var account = new Account(
        Required("Cloudinary:CloudName"),
        Required("Cloudinary:ApiKey"),
        Required("Cloudinary:ApiSecret"));
    var cloudinary = new Cloudinary(account);
    cloudinary.Api.Secure = true;
    return cloudinary;
});

// JWT
var jwtKey = Encoding.UTF8.GetBytes(Required("Jwt:Key"));
if (jwtKey.Length < 32)
{
    throw new InvalidOperationException("JWT-ключ повинен містити щонайменше 32 байти.");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = Required("Jwt:Issuer"),
        ValidAudience = Required("Jwt:Audience"),

        IssuerSigningKey = new SymmetricSecurityKey(jwtKey),

        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },

        NameClaimType = JwtRegisteredClaimNames.Sub,
        RoleClaimType = "role",

        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal;

            var userIdValue = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);

            var tokenVersion = principal?.FindFirstValue("token_version");

            if (!Guid.TryParse(userIdValue, out var userId) || string.IsNullOrWhiteSpace(tokenVersion))
            {
                context.Fail("Недійсний токен.");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<IdentityDbContext>();

            var user = await db.Users
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    u => u.Id == userId,
                    context.HttpContext.RequestAborted);

            if (user == null || !user.IsActive || !user.EmailConfirmed || string.IsNullOrWhiteSpace(user.SecurityStamp))
            {
                context.Fail("Обліковий запис недоступний.");
                return;
            }

            var tokenService = context.HttpContext.RequestServices.GetRequiredService<ITokenService>();

            var currentVersion = tokenService.GetTokenVersion(user);

            if (!string.Equals(currentVersion, tokenVersion, StringComparison.Ordinal))
            {
                context.Fail("Токен більше не дійсний.");
            }
        },

        OnChallenge = async context =>
        {
            context.HandleResponse();

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;

                context.Response.Headers["WWW-Authenticate"] = "Bearer";

                await context.Response.WriteAsJsonAsync(
                    new MessageResponse("Потрібна авторизація або токен недійсний."),
                    context.HttpContext.RequestAborted);
            }
        },

        OnForbidden = async context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;

            await context.Response.WriteAsJsonAsync(
                new MessageResponse("Недостатньо прав для виконання цієї дії."),
                context.HttpContext.RequestAborted);
        }
    };
});

builder.Services.AddAuthorization();

// CORS
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("auth", context =>
    {
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            ipAddress,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        await context.HttpContext.Response.WriteAsJsonAsync(
            new MessageResponse("Забагато запитів. Спробуйте пізніше."), cancellationToken);
    };
});

// RabbitMQ and MassTransit
builder.Services.AddMassTransit(x =>
{
    x.AddEntityFrameworkOutbox<IdentityDbContext>(options =>
    {
        options.UseSqlServer();
        options.UseBusOutbox();
    });

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(
            Required("RabbitMQ:Host"),
            Required("RabbitMQ:VirtualHost"),
            host =>
            {
                host.Username(Required("RabbitMQ:Username"));
                host.Password(Required("RabbitMQ:Password"));
            });
        cfg.ConfigureEndpoints(context);
    });
});

// Exception Handling
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

// Controllers and Validation
builder.Services.AddControllers(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

    var messages = options.ModelBindingMessageProvider;

    messages.SetMissingRequestBodyRequiredValueAccessor(() => "Тіло запиту є обов'язковим.");

    messages.SetAttemptedValueIsInvalidAccessor((_, _) => "Некоректне значення.");

    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => "Некоректне значення.");

    messages.SetValueMustNotBeNullAccessor(_ => "Значення є обов'язковим.");

    messages.SetValueMustBeANumberAccessor(_ => "Значення має бути числом.");
})
.ConfigureApiBehaviorOptions(options =>
{
    options.SuppressMapClientErrors = true;

    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(
                x => x.Key,
                x => x.Value!.Errors.Select(error =>
                    error.Exception != null ||
                    x.Key.StartsWith("$") ||
                    string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "Некоректне значення або формат даних."
                        : error.ErrorMessage
                ).ToArray());

        return new BadRequestObjectResult(new
        {
            message = "Перевірте введені дані.",
            errors
        });
    };
});

// Swagger
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Domix Identity Service",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer",
        new OpenApiSecurityScheme
        {
            Description = "Введіть JWT-токен",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
});

var app = builder.Build();

// Middleware
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();

app.UseCors("Frontend");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Health Check
app.MapGet("/health", () => Results.Ok(new
{
    status = "Сервіс працює"
}))
.AllowAnonymous();

// Internal authorization check
app.MapGet("/internal/auth/validate",
    () => Results.NoContent())
    .RequireAuthorization()
    .ExcludeFromDescription();

// Migrations and Identity Seed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<IdentityDbContext>();

    await db.Database.MigrateAsync();

    await IdentitySeed.SeedAsync(scope.ServiceProvider);
}

app.Run();