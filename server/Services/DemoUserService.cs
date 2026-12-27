using System.Security.Cryptography;
using System.Text;

namespace GithubSearch.Api.Services;

/// <summary>Checks login details.</summary>
public interface IUserService
{
    bool AreCredentialsValid(string? username, string? password);
}

/// <summary>A demo user, as defined in appsettings.Development.json.</summary>
public record DemoUser(string Username, string Password);

/// <summary>
/// Checks login details against the demo users in the configuration.
/// A production system would use a database with hashed passwords instead.
/// </summary>
public class DemoUserService(DemoUser[] users) : IUserService
{
    public bool AreCredentialsValid(string? username, string? password)
    {
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            return false;
        }

        var user = users.FirstOrDefault(user => user.Username == username);

        return user is not null && PasswordsMatch(user.Password, password);
    }

    // Takes the same time wherever the first difference is, so timing reveals nothing.
    private static bool PasswordsMatch(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(actual));
}