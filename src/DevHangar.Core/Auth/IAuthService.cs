namespace DevHangar.Core.Auth;

public interface IAuthService
{
    /// <summary>
    /// Run once at startup: applies a password reset and, on a fresh install, creates and logs the setup token.
    /// </summary>
    Task InitializeAsync(CancellationToken cancellationToken);

    Task<AuthStatus> GetStatusAsync(string? sessionToken, CancellationToken cancellationToken);

    Task<bool> IsAuthenticatedAsync(string? sessionToken, CancellationToken cancellationToken);

    /// <summary>Creates the first password with the setup token. Returns a session token.</summary>
    Task<string> SetUpAsync(string setupToken, string password, CancellationToken cancellationToken);

    /// <summary>Checks the password. Returns a session token.</summary>
    Task<string> LogInAsync(string password, CancellationToken cancellationToken);
}
