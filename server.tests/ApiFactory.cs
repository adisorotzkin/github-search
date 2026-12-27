using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using GithubSearch.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace GithubSearch.Api.Tests;

/// <summary>
/// Runs the real API in memory. Only GitHub and the clock are replaced, so the tests are fast,
/// work offline and do not wait.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public FakeGitHub GitHub { get; } = new();

    public FakeClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The demo users are defined in appsettings.Development.json.
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.AddHttpClient<IGitHubSearchService, GitHubSearchService>()
                .ConfigurePrimaryHttpMessageHandler(() => GitHub);
        });
    }

    /// <summary>Logs in with one of the demo users, and returns a client that sends the token.</summary>
    public async Task<HttpClient> LogInAsync(string username)
    {
        var client = CreateClient();
        var password = username == "demo1" ? "Demo1-Pass!" : "Demo2-Pass!";

        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        response.EnsureSuccessStatusCode();
        var accessToken = await response.Content.ReadFromJsonAsync<AccessToken>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken!.Token);
        return client;
    }
}

/// <summary>Answers instead of GitHub, and remembers the last request it received.</summary>
public class FakeGitHub : HttpMessageHandler
{
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

    public string Body { get; set; } = """{ "total_count": 0, "items": [] }""";

    public HttpRequestMessage? LastRequest { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;

        return Task.FromResult(new HttpResponseMessage(Status)
        {
            Content = new StringContent(Body, Encoding.UTF8, "application/json")
        });
    }
}

/// <summary>A clock that a test can move forward.</summary>
public class FakeClock : TimeProvider
{
    private TimeSpan _offset;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _offset;

    public void Advance(TimeSpan time) => _offset += time;
}
