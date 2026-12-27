using System.Text.Json;

namespace GithubSearch.Api.Services;

/// <summary>Searches public repositories on GitHub.</summary>
public interface IGitHubSearchService
{
    Task<JsonElement> SearchAsync(string keyword, CancellationToken cancellationToken);
}

/// <summary>Calls the GitHub REST API from the server side.</summary>
public class GitHubSearchService(HttpClient httpClient) : IGitHubSearchService
{
    public async Task<JsonElement> SearchAsync(string keyword, CancellationToken cancellationToken)
    {
        // Escape the keyword so spaces and special characters are sent safely in the URL.
        var url = $"search/repositories?q={Uri.EscapeDataString(keyword)}";

        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        // Keep the raw JSON, because a bookmark must store the entire repository object.
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
    }
}