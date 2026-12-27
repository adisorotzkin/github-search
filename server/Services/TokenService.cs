using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GithubSearch.Api.Services;

/// <summary>JWT settings, as defined in appsettings.json.</summary>
public record JwtSettings(string Issuer, string Audience, int LifetimeMinutes);

/// <summary>A signed token and the time it expires.</summary>
public record AccessToken(string Token, DateTime ExpiresAtUtc);

/// <summary>Creates signed tokens for users who logged in.</summary>
public interface ITokenService
{
    AccessToken CreateToken(string username);
}

/// <summary>Creates JWTs signed with the server's key.</summary>
public class TokenService(JwtSettings settings, SecurityKey signingKey) : ITokenService
{
    public AccessToken CreateToken(string username)
    {
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(settings.LifetimeMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Expires = expiresAtUtc,
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256),

            // A token can be read by anyone who holds it, so it never contains secrets.
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, username),

                // A new ID for every login. The user's session will be stored under it.
                new Claim(JwtRegisteredClaimNames.Sid, Guid.NewGuid().ToString())
            ])
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expiresAtUtc);
    }
}