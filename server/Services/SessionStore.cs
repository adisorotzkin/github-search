using System.Text.Json;

namespace GithubSearch.Api.Services;

/// <summary>Our own session implementation. Keeps each user's bookmarks on the server.</summary>
public interface ISessionStore
{
    /// <summary>The most bookmarks one user can save, so a user cannot fill the server's memory.</summary>
    const int MaxBookmarks = 100;

    IReadOnlyList<JsonElement> GetBookmarks(string username);

    /// <summary>Returns false if the user has reached the bookmark limit.</summary>
    bool TryAddBookmark(string username, long repositoryId, JsonElement repository);

    void RemoveBookmark(string username, long repositoryId);
}

/// <summary>
/// Keeps sessions in the server's memory, so they are lost when the server restarts.
/// To keep them permanently, replace this class with one that uses Redis or a database.
/// </summary>
public class InMemorySessionStore(TimeProvider clock) : ISessionStore
{
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromHours(24);

    // Requests run at the same time, so only one of them may touch the sessions at any moment.
    private readonly Lock _lock = new();
    private readonly Dictionary<string, UserSession> _sessions = [];

    public IReadOnlyList<JsonElement> GetBookmarks(string username)
    {
        lock (_lock)
        {
            // Return a copy, so the list cannot change while it is being sent to the client.
            return [.. OpenSession(username).Bookmarks.Values];
        }
    }

    public bool TryAddBookmark(string username, long repositoryId, JsonElement repository)
    {
        lock (_lock)
        {
            var bookmarks = OpenSession(username).Bookmarks;

            // Saving the same repository again changes nothing, so it is not an error.
            if (bookmarks.ContainsKey(repositoryId))
            {
                return true;
            }

            if (bookmarks.Count >= ISessionStore.MaxBookmarks)
            {
                return false;
            }

            bookmarks.Add(repositoryId, repository);
            return true;
        }
    }

    public void RemoveBookmark(string username, long repositoryId)
    {
        lock (_lock)
        {
            OpenSession(username).Bookmarks.Remove(repositoryId);
        }
    }

    // Finds the user's session, or creates one, and marks it as used now.
    private UserSession OpenSession(string username)
    {
        RemoveExpiredSessions();

        if (!_sessions.TryGetValue(username, out var session))
        {
            session = new UserSession();
            _sessions.Add(username, session);
        }

        session.LastUsedAt = clock.GetUtcNow();
        return session;
    }

    // Frees the memory of sessions that nobody has used for a while.
    private void RemoveExpiredSessions()
    {
        var oldestAllowed = clock.GetUtcNow() - IdleTimeout;

        foreach (var (username, session) in _sessions)
        {
            if (session.LastUsedAt < oldestAllowed)
            {
                _sessions.Remove(username);
            }
        }
    }

    /// <summary>One user's data. Bookmarks are kept by repository ID, in the order they were added.</summary>
    private sealed class UserSession
    {
        public OrderedDictionary<long, JsonElement> Bookmarks { get; } = [];

        public DateTimeOffset LastUsedAt { get; set; }
    }
}