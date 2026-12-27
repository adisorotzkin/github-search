using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GithubSearch.Api.Tests;

public sealed class SearchTests : IDisposable
{
    private readonly ApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Search_returns_everything_that_GitHub_returned()
    {
        _api.GitHub.Body = """{ "total_count": 1, "items": [{ "id": 1, "stargazers_count": 5 }] }""";
        var client = await _api.LogInAsync("demo1");

        var result = await client.GetFromJsonAsync<JsonElement>("/api/repositories/search?q=calendar");

        var expected = JsonDocument.Parse(_api.GitHub.Body).RootElement;
        Assert.True(JsonElement.DeepEquals(expected, result));
    }

    [Fact]
    public async Task Special_characters_are_sent_to_GitHub_as_part_of_the_keyword()
    {
        var client = await _api.LogInAsync("demo1");

        await client.GetAsync("/api/repositories/search?q=c%23%20%26%20net");

        Assert.Equal(
            "https://api.github.com/search/repositories?q=c%23%20%26%20net",
            _api.GitHub.LastRequest?.RequestUri?.AbsoluteUri);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(257)]
    public async Task Invalid_keyword_is_rejected_without_calling_GitHub(int length)
    {
        var client = await _api.LogInAsync("demo1");

        var response = await client.GetAsync($"/api/repositories/search?q={new string('a', length)}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(_api.GitHub.LastRequest);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.UnprocessableEntity, HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.ServiceUnavailable, HttpStatusCode.BadGateway)]
    public async Task GitHub_error_is_translated_for_the_client(
        HttpStatusCode gitHubStatus, HttpStatusCode expectedStatus)
    {
        _api.GitHub.Status = gitHubStatus;
        var client = await _api.LogInAsync("demo1");

        var response = await client.GetAsync("/api/repositories/search?q=calendar");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Fact]
    public async Task Answer_that_is_not_JSON_is_reported_as_GitHub_being_unavailable()
    {
        _api.GitHub.Body = "<html>Blocked</html>";
        var client = await _api.LogInAsync("demo1");

        var response = await client.GetAsync("/api/repositories/search?q=calendar");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }
}
