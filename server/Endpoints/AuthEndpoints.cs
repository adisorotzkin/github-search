using GithubSearch.Api.Services;

namespace GithubSearch.Api.Endpoints;

/// <summary>The login details sent by the client.</summary>
public record LoginRequest(string? Username, string? Password);

/// <summary>HTTP endpoint for logging in.</summary>
public static class AuthEndpoints
{
    /// <summary>Name of the rate limit that slows down password guessing.</summary>
    public const string LoginRateLimit = "login";

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        // The only endpoint that works without a token, because this is where users get one.
        app.MapPost("/api/auth/login", Login)
            .AllowAnonymous()
            .RequireRateLimiting(LoginRateLimit);
    }

    // POST /api/auth/login
    private static IResult Login(LoginRequest request, IUserService users, ITokenService tokens)
    {
        if (!users.AreCredentialsValid(request.Username, request.Password))
        {
            // The same message for both cases, so it does not reveal which usernames exist.
            return Results.Problem("Wrong username or password.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return Results.Ok(tokens.CreateToken(request.Username!));
    }
}