using System.Security.Claims;
using System.Text.Json;
using GithubSearch.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GithubSearch.Api.Endpoints;

/// <summary>HTTP endpoints for the bookmarks of the logged-in user.</summary>
public static class BookmarkEndpoints
{
    // A GitHub repository is about 6 KB, so this leaves plenty of room.
    private const int MaxRepositoryBytes = 64 * 1024;

    public static void MapBookmarkEndpoints(this IEndpointRouteBuilder app)
    {
        // Everything in this group requires a valid token.
        var bookmarks = app.MapGroup("/api/bookmarks").RequireAuthorization();

        bookmarks.MapGet("/", GetAll);
        bookmarks.MapPost("/", Add).WithMetadata(new RequestSizeLimitAttribute(MaxRepositoryBytes));
        bookmarks.MapDelete("/{repositoryId:long}", Remove);
    }

    // GET /api/bookmarks
    private static IResult GetAll(ClaimsPrincipal user, ISessionStore sessions) =>
        Results.Ok(sessions.GetBookmarks(GetUsername(user)));

    // POST /api/bookmarks - the body is the entire repository object, as GitHub returned it.
    private static IResult Add(JsonElement repository, ClaimsPrincipal user, ISessionStore sessions)
    {
        if (!TryGetRepositoryId(repository, out var repositoryId))
        {
            return Results.Problem("A repository with a numeric id is required.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return sessions.TryAddBookmark(GetUsername(user), repositoryId, repository)
            ? Results.NoContent()
            : Results.Problem($"You can save up to {ISessionStore.MaxBookmarks} bookmarks.",
                statusCode: StatusCodes.Status409Conflict);
    }

    // DELETE /api/bookmarks/{repositoryId}
    private static IResult Remove(long repositoryId, ClaimsPrincipal user, ISessionStore sessions)
    {
        sessions.RemoveBookmark(GetUsername(user), repositoryId);
        return Results.NoContent();
    }

    // The username comes from the signed token and never from the request itself,
    // so a user cannot reach another user's bookmarks.
    private static string GetUsername(ClaimsPrincipal user) =>
        user.Identity?.Name ?? throw new InvalidOperationException("The token has no username.");

    private static bool TryGetRepositoryId(JsonElement repository, out long id)
    {
        id = 0;

        return repository.ValueKind == JsonValueKind.Object
            && repository.TryGetProperty("id", out var idProperty)
            && idProperty.ValueKind == JsonValueKind.Number
            && idProperty.TryGetInt64(out id);
    }
}