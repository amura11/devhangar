using System.Security.Cryptography;
using System.Text;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Domain;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Auth;

public sealed class AuthService(
    DevHangarOptions options,
    ISettingsStore settings,
    AuthSecrets secrets,
    LoginThrottle throttle,
    SessionTokens sessions,
    ILogger<AuthService> logger) : IAuthService
{
    public const int MinimumPasswordLength = 8;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (!options.AuthRequired)
        {
            logger.LogWarning("Authentication is turned off (DEVHANGAR_AUTH=disabled). Anyone who can reach this port controls the host.");

            return;
        }

        if (options.ResetPassword)
        {
            await settings.SetAsync(Setting.AdminPasswordHashKey, "", cancellationToken);
            logger.LogWarning("DEVHANGAR_RESET_PASSWORD is set: the stored password was cleared. Remove the variable, or it clears the password on every start.");
        }

        if (await IsPasswordSetAsync(cancellationToken))
        {
            return;
        }

        secrets.SetupToken = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        logger.LogWarning(
            "No admin password is set yet. Open DevHangar in your browser and create one with this setup token: {SetupToken}",
            secrets.SetupToken);
    }

    public async Task<AuthStatus> GetStatusAsync(string? sessionToken, CancellationToken cancellationToken)
    {
        if (!options.AuthRequired)
        {
            return new AuthStatus(false, true, true);
        }

        var passwordSet = await IsPasswordSetAsync(cancellationToken);
        var authenticated = await IsAuthenticatedAsync(sessionToken, cancellationToken);

        return new AuthStatus(true, passwordSet, authenticated);
    }

    public async Task<bool> IsAuthenticatedAsync(string? sessionToken, CancellationToken cancellationToken)
    {
        if (!options.AuthRequired)
        {
            return true;
        }

        var stamp = await ReadStampAsync(cancellationToken);

        if (stamp is null)
        {
            return false;
        }

        return sessions.IsValid(sessionToken, stamp);
    }

    public async Task<string> SetUpAsync(string setupToken, string password, CancellationToken cancellationToken)
    {
        if (!options.AuthRequired || await IsPasswordSetAsync(cancellationToken))
        {
            throw DevHangarException.Conflict("A password is already set.");
        }

        EnsureNotBlocked();

        if (!IsSetupTokenCorrect(setupToken))
        {
            throttle.RecordFailure();

            throw DevHangarException.Unauthorized("The setup token is wrong. It is printed in the container log.");
        }

        if (password is null || password.Length < MinimumPasswordLength)
        {
            throw DevHangarException.Invalid($"Use a password of at least {MinimumPasswordLength} characters.");
        }

        await settings.SetAsync(Setting.AdminPasswordHashKey, PasswordHasher.Hash(password), cancellationToken);
        secrets.SetupToken = null;
        throttle.Reset();

        return await CreateSessionAsync(cancellationToken);
    }

    public async Task<string> LogInAsync(string password, CancellationToken cancellationToken)
    {
        EnsureNotBlocked();

        var correct = await IsPasswordCorrectAsync(password ?? "", cancellationToken);

        if (!correct)
        {
            throttle.RecordFailure();

            throw DevHangarException.Unauthorized("Wrong password.");
        }

        throttle.Reset();

        return await CreateSessionAsync(cancellationToken);
    }

    private void EnsureNotBlocked()
    {
        if (throttle.IsBlocked())
        {
            throw DevHangarException.TooManyRequests("Too many failed attempts. Wait a minute and try again.");
        }
    }

    private bool IsSetupTokenCorrect(string? candidate)
    {
        var expected = secrets.SetupToken;

        if (expected is null || candidate is null)
        {
            return false;
        }

        return FixedTimeEquals(candidate.Trim(), expected);
    }

    private async Task<bool> IsPasswordSetAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(options.AdminPassword))
        {
            return true;
        }

        var stored = await settings.GetAsync(Setting.AdminPasswordHashKey, cancellationToken);

        return !string.IsNullOrEmpty(stored);
    }

    private async Task<bool> IsPasswordCorrectAsync(string password, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(options.AdminPassword))
        {
            return FixedTimeEquals(password, options.AdminPassword);
        }

        var stored = await settings.GetAsync(Setting.AdminPasswordHashKey, cancellationToken);

        if (string.IsNullOrEmpty(stored))
        {
            return false;
        }

        return PasswordHasher.Verify(password, stored);
    }

    /// <summary>
    /// What a session must carry to still be valid. It changes whenever the password does.
    /// </summary>
    private async Task<string?> ReadStampAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(options.AdminPassword))
        {
            return Fingerprint("env:" + options.AdminPassword);
        }

        var stored = await settings.GetAsync(Setting.AdminPasswordHashKey, cancellationToken);

        if (string.IsNullOrEmpty(stored))
        {
            return null;
        }

        return Fingerprint("stored:" + stored);
    }

    private async Task<string> CreateSessionAsync(CancellationToken cancellationToken)
    {
        var stamp = await ReadStampAsync(cancellationToken);

        return sessions.Create(stamp ?? "");
    }

    private static string Fingerprint(string text)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));

        return Convert.ToHexStringLower(hash);
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftHash = SHA256.HashData(Encoding.UTF8.GetBytes(left));
        var rightHash = SHA256.HashData(Encoding.UTF8.GetBytes(right));

        return CryptographicOperations.FixedTimeEquals(leftHash, rightHash);
    }
}
