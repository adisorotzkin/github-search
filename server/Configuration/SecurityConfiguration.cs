using System.Security.Cryptography;
using System.Threading.RateLimiting;
using GithubSearch.Api.Endpoints;
using GithubSearch.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GithubSearch.Api.Configuration;

/// <summary>Registers authentication and the login rate limit.</summary>
public static class SecurityConfiguration
{
    private const int LoginAttemptsPerMinute = 5;

    public static void AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection("Jwt").Get<JwtSettings>()
            ?? throw new InvalidOperationException("The Jwt section is not configured.");

        // Without this check, a missing section would look like a wrong password.
        var demoUsers = configuration.GetSection("DemoUsers").Get<DemoUser[]>()
            ?? throw new InvalidOperationException("The DemoUsers section is not configured.");

        // A random key at every startup means there is no secret to leak in the repository.
        // The trade-off: restarting the server logs everyone out. Sessions are kept in memory
        // and are lost at the same moment, so nothing else is affected.
        SecurityKey signingKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

        services.AddSingleton(settings);
        services.AddSingleton(signingKey);
        services.AddSingleton<IUserService>(new DemoUserService(demoUsers));
        services.AddSingleton<ITokenService, TokenService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Keep the original claim names, such as "sub" and "sid".
                options.MapInboundClaims = false;

                // Signature, issuer, audience and expiration are all checked.
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = settings.Issuer,
                    ValidAudience = settings.Audience,
                    IssuerSigningKey = signingKey,
                    ValidateIssuerSigningKey = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = JwtRegisteredClaimNames.Sub,

                    // By default a token is accepted for five minutes after it expires.
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization();
    }

    public static void AddLoginRateLimit(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            // Count login attempts separately for each IP address.
            options.AddPolicy(AuthEndpoints.LoginRateLimit, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = LoginAttemptsPerMinute,
                        Window = TimeSpan.FromMinutes(1)
                    }));

            options.OnRejected = async (context, _) =>
                await Results.Problem("Too many login attempts. Try again in a minute.",
                        statusCode: StatusCodes.Status429TooManyRequests)
                    .ExecuteAsync(context.HttpContext);
        });
    }
}