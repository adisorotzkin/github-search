using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GithubSearch.Api.Tests;

public sealed class BookmarkTests : IDisposable
{
    private const string BookmarksUrl = "/api/bookmarks";

    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Bookmark_keeps_the_entire_repository()
    {
        var client = await _api.LogInAsync("demo1");
        var repository = JsonDocument.Parse(
            """{ "id": 1, "name": "calendar", "owner": { "login": "owner" }, "topics": ["date", null] }""")
            .RootElement;

        await client.PostAsJsonAsync(BookmarksUrl, repository);

        var saved = Assert.Single(await GetBookmarksAsync(client));
        Assert.True(JsonElement.DeepEquals(repository, saved));
    }

    [Fact]
    public async Task Same_repository_is_saved_only_once()
    {
        var client = await _api.LogInAsync("demo1");

        await AddBookmarkAsync(client, id: 1);
        var response = await AddBookmarkAsync(client, id: 1);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Single(await GetBookmarksAsync(client));
    }

    [Fact]
    public async Task Removed_bookmark_disappears_and_the_others_stay()
    {
        var client = await _api.LogInAsync("demo1");
        await AddBookmarkAsync(client, id: 1);
        await AddBookmarkAsync(client, id: 2);

        await client.DeleteAsync($"{BookmarksUrl}/1");

        var remaining = Assert.Single(await GetBookmarksAsync(client));
        Assert.Equal(2, remaining.GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task User_cannot_see_or_remove_the_bookmarks_of_another_user()
    {
        var owner = await _api.LogInAsync("demo1");
        var other = await _api.LogInAsync("demo2");
        await AddBookmarkAsync(owner, id: 1);

        Assert.Empty(await GetBookmarksAsync(other));

        await other.DeleteAsync($"{BookmarksUrl}/1");
        Assert.Single(await GetBookmarksAsync(owner));
    }

    [Fact]
    public async Task User_can_save_up_to_100_bookmarks()
    {
        var client = await _api.LogInAsync("demo1");

        for (var id = 1; id <= 100; id++)
        {
            await AddBookmarkAsync(client, id);
        }

        var response = await AddBookmarkAsync(client, id: 101);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(100, (await GetBookmarksAsync(client)).Length);
    }

    [Theory]
    [InlineData("""{ "name": "no id" }""")]
    [InlineData("""{ "id": "text" }""")]
    [InlineData("[]")]
    public async Task Body_that_is_not_a_repository_is_rejected(string body)
    {
        var client = await _api.LogInAsync("demo1");

        var response = await client.PostAsJsonAsync(BookmarksUrl, JsonDocument.Parse(body).RootElement);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Bookmarks_stay_after_logging_in_again()
    {
        await AddBookmarkAsync(await _api.LogInAsync("demo1"), id: 1);

        var clientAfterNewLogin = await _api.LogInAsync("demo1");

        Assert.Single(await GetBookmarksAsync(clientAfterNewLogin));
    }

    [Fact]
    public async Task Session_is_removed_only_after_24_hours_without_use()
    {
        await AddBookmarkAsync(await _api.LogInAsync("demo1"), id: 1);

        // Each visit starts the 24 hours again.
        _api.Clock.Advance(TimeSpan.FromHours(23));
        Assert.Single(await GetBookmarksAsync(await _api.LogInAsync("demo1")));

        _api.Clock.Advance(TimeSpan.FromHours(23));
        Assert.Single(await GetBookmarksAsync(await _api.LogInAsync("demo1")));

        _api.Clock.Advance(TimeSpan.FromHours(25));
        Assert.Empty(await GetBookmarksAsync(await _api.LogInAsync("demo1")));
    }

    private static Task<HttpResponseMessage> AddBookmarkAsync(HttpClient client, long id) =>
        client.PostAsJsonAsync(BookmarksUrl, new { id, name = $"repository-{id}" });

    private static async Task<JsonElement[]> GetBookmarksAsync(HttpClient client) =>
        await client.GetFromJsonAsync<JsonElement[]>(BookmarksUrl) ?? [];
}
