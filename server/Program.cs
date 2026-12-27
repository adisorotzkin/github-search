using GithubSearch.Api.Endpoints;
using GithubSearch.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Fail at startup, with a clear message, if the GitHub address is missing.
var gitHubBaseUrl = builder.Configuration["GitHub:BaseUrl"]
    ?? throw new InvalidOperationException("GitHub:BaseUrl is not configured.");

builder.Services.AddHttpClient<IGitHubSearchService, GitHubSearchService>(client =>
{
    client.BaseAddress = new Uri(gitHubBaseUrl);

    // The default timeout is 100 seconds, which is too long for a user to wait.
    client.Timeout = TimeSpan.FromSeconds(10);

    // GitHub rejects requests without a User-Agent header.
    client.DefaultRequestHeaders.UserAgent.ParseAdd("GithubSearch-App");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
});

var app = builder.Build();

app.MapRepositoryEndpoints();

app.Run();