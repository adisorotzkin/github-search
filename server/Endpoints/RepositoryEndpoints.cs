using System.Net;
using System.Text.Json;
using GithubSearch.Api.Services;

namespace GithubSearch.Api.Endpoints;

/// <summary>HTTP endpoints for searching GitHub repositories.</summary>
public static class RepositoryEndpoints
{
    // Stops very long queries before they are sent to GitHub.
    private const int MaxKeywordLength = 256;

    public static void MapRepositoryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/repositories/search", SearchAsync)
            .RequireAuthorization();
    }

    // GET /api/repositories/search?q=keyword
    private static async Task<IResult> SearchAsync(
        string? q,
        IGitHubSearchService gitHub,
        CancellationToken cancellationToken)
    {
        var keyword = q?.Trim();

        if (string.IsNullOrEmpty(keyword))
        {
            return Error("Search keyword is required.", StatusCodes.Status400BadRequest);
        }

        if (keyword.Length > MaxKeywordLength)
        {
            return Error($"Search keyword is limited to {MaxKeywordLength} characters.",
                StatusCodes.Status400BadRequest);
        }

        try
        {
            return Results.Ok(await gitHub.SearchAsync(keyword, cancellationToken));
        }
        catch (HttpRequestException ex)
        {
            return ToErrorResult(ex.StatusCode);
        }
        catch (JsonException)
        {
            // The answer was not JSON, for example a page from a proxy that blocked the request.
            return Error("GitHub is currently unavailable.", StatusCodes.Status502BadGateway);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The user is still waiting, so it was GitHub that took too long.
            return Error("GitHub took too long to respond.", StatusCodes.Status504GatewayTimeout);
        }
    }

    // Translates a GitHub failure into a clear response for our client.
    private static IResult ToErrorResult(HttpStatusCode? gitHubStatus) => gitHubStatus switch
    {
        HttpStatusCode.UnprocessableEntity =>
            Error("GitHub could not process this search.", StatusCodes.Status400BadRequest),

        // GitHub uses both codes when too many searches are made in a short time.
        HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests =>
            Error("GitHub rate limit reached. Try again in a minute.", StatusCodes.Status429TooManyRequests),

        _ => Error("GitHub is currently unavailable.", StatusCodes.Status502BadGateway)
    };

    private static IResult Error(string message, int statusCode) =>
        Results.Problem(message, statusCode: statusCode);
}