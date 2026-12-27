using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace GithubSearch.Api.Tests;

public sealed class AuthTests : IDisposable
{
    // xUnit creates this class again for every test, so each test gets a new server.
    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Theory]
    [InlineData("demo1", "wrong")]
    [InlineData("unknown", "Demo1-Pass!")]
    [InlineData("demo1", null)]
    public async Task Login_with_wrong_details_is_rejected(string? username, string? password)
    {
        var response = await _api.CreateClient()
            .PostAsJsonAsync("/api/auth/login", new { username, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_is_blocked_after_five_attempts_in_a_minute()
    {
        var client = _api.CreateClient();
        var statuses = new List<HttpStatusCode>();

        for (var attempt = 1; attempt <= 6; attempt++)
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/login", new { username = "demo1", password = "wrong" });
            statuses.Add(response.StatusCode);
        }

        Assert.All(statuses.Take(5), status => Assert.Equal(HttpStatusCode.Unauthorized, status));
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses.Last());
    }

    [Theory]
    [InlineData("/api/repositories/search?q=calendar")]
    [InlineData("/api/bookmarks")]
    public async Task Request_without_a_token_is_rejected(string url)
    {
        var response = await _api.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_signed_by_another_server_is_rejected()
    {
        // Every server creates its own signing key, so this token is valid only on the other one.
        using var otherApi = new ApiFactory();
        var otherClient = await otherApi.LogInAsync("demo1");

        var client = _api.CreateClient();
        client.DefaultRequestHeaders.Authorization = otherClient.DefaultRequestHeaders.Authorization;
        var response = await client.GetAsync("/api/bookmarks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_with_changed_content_is_rejected()
    {
        var client = await _api.LogInAsync("demo1");
        var parts = client.DefaultRequestHeaders.Authorization!.Parameter!.Split('.');

        // Replace the username inside the token, and keep the original signature.
        var payload = Base64Decode(parts[1]).Replace("demo1", "demo2");
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", $"{parts[0]}.{Base64Encode(payload)}.{parts[2]}");
        var response = await client.GetAsync("/api/bookmarks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static string Base64Decode(string text) =>
        Encoding.UTF8.GetString(Base64Url.DecodeFromChars(text));

    private static string Base64Encode(string text) =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes(text));
}
