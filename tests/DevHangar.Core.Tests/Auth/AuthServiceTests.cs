using DevHangar.Core.Auth;
using DevHangar.Core.Tests.Fakes;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.Auth;

public class AuthServiceTests
{
    private const string Password = "correct horse";

    private readonly FakeSettingsStore _settings = new();
    private readonly FakeTimeProvider _time = new();
    private readonly IDataProtectionProvider _protection = new EphemeralDataProtectionProvider();
    private readonly AuthSecrets _secrets = new();

    private AuthService CreateService(DevHangarOptions? options = null)
    {
        var resolved = options ?? new DevHangarOptions { DataDir = "/data" };
        var sessions = new SessionTokens(_protection, _time);

        return new AuthService(resolved, _settings, _secrets, new LoginThrottle(_time), sessions, NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task Initialize_OnAFreshInstall_CreatesASetupToken()
    {
        var service = CreateService();

        await service.InitializeAsync(CancellationToken.None);

        Assert.False(string.IsNullOrEmpty(_secrets.SetupToken));
    }

    [Fact]
    public async Task Initialize_WhenAPasswordExists_CreatesNoSetupToken()
    {
        var service = CreateService();
        await service.InitializeAsync(CancellationToken.None);
        await service.SetUpAsync(_secrets.SetupToken!, Password, CancellationToken.None);
        _secrets.SetupToken = null;

        await service.InitializeAsync(CancellationToken.None);

        Assert.Null(_secrets.SetupToken);
    }

    [Fact]
    public async Task Initialize_WithAnEnvironmentPassword_CreatesNoSetupToken()
    {
        var service = CreateService(new DevHangarOptions { DataDir = "/data", AdminPassword = Password });

        await service.InitializeAsync(CancellationToken.None);

        Assert.Null(_secrets.SetupToken);
    }

    [Fact]
    public async Task Initialize_WithAReset_ForgetsThePasswordAndIssuesANewToken()
    {
        var service = CreateService();
        await service.InitializeAsync(CancellationToken.None);
        var oldSession = await service.SetUpAsync(_secrets.SetupToken!, Password, CancellationToken.None);
        var resetting = CreateService(new DevHangarOptions { DataDir = "/data", ResetPassword = true });

        await resetting.InitializeAsync(CancellationToken.None);

        Assert.NotNull(_secrets.SetupToken);
        Assert.False(await resetting.IsAuthenticatedAsync(oldSession, CancellationToken.None));
    }

    [Fact]
    public async Task SetUp_WithTheRightToken_StoresOnlyAHashAndSignsIn()
    {
        var service = CreateService();
        await service.InitializeAsync(CancellationToken.None);

        var session = await service.SetUpAsync(_secrets.SetupToken!, Password, CancellationToken.None);

        var stored = await _settings.GetAsync("AdminPasswordHash", CancellationToken.None);
        Assert.DoesNotContain(Password, stored, StringComparison.Ordinal);
        Assert.True(await service.IsAuthenticatedAsync(session, CancellationToken.None));
        Assert.Null(_secrets.SetupToken);
    }

    [Fact]
    public async Task SetUp_WithTheWrongToken_IsRefused()
    {
        var service = CreateService();
        await service.InitializeAsync(CancellationToken.None);

        var failure = await Assert.ThrowsAsync<DevHangarException>(() => service.SetUpAsync("nope", Password, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Unauthorized, failure.Kind);
    }

    [Fact]
    public async Task SetUp_WithAShortPassword_IsRefused()
    {
        var service = CreateService();
        await service.InitializeAsync(CancellationToken.None);

        var failure = await Assert.ThrowsAsync<DevHangarException>(() => service.SetUpAsync(_secrets.SetupToken!, "short", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Invalid, failure.Kind);
    }

    [Fact]
    public async Task SetUp_WhenAPasswordIsAlreadySet_IsRefused()
    {
        var service = CreateService();
        await service.InitializeAsync(CancellationToken.None);
        var token = _secrets.SetupToken!;
        await service.SetUpAsync(token, Password, CancellationToken.None);

        var failure = await Assert.ThrowsAsync<DevHangarException>(() => service.SetUpAsync(token, "another password", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Conflict, failure.Kind);
    }

    [Fact]
    public async Task LogIn_WithTheRightPassword_ReturnsAWorkingSession()
    {
        var service = await CreateServiceWithPasswordAsync();

        var session = await service.LogInAsync(Password, CancellationToken.None);

        Assert.True(await service.IsAuthenticatedAsync(session, CancellationToken.None));
    }

    [Fact]
    public async Task LogIn_WithTheWrongPassword_IsRefused()
    {
        var service = await CreateServiceWithPasswordAsync();

        var failure = await Assert.ThrowsAsync<DevHangarException>(() => service.LogInAsync("wrong password", CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.Unauthorized, failure.Kind);
    }

    [Fact]
    public async Task LogIn_AfterTooManyFailures_IsBlockedEvenWithTheRightPassword()
    {
        var service = await CreateServiceWithPasswordAsync();

        for (var attempt = 0; attempt < LoginThrottle.MaxFailures; attempt++)
        {
            await Assert.ThrowsAsync<DevHangarException>(() => service.LogInAsync("wrong password", CancellationToken.None));
        }

        var failure = await Assert.ThrowsAsync<DevHangarException>(() => service.LogInAsync(Password, CancellationToken.None));

        Assert.Equal(DevHangarErrorKind.TooManyRequests, failure.Kind);
    }

    [Fact]
    public async Task LogIn_WithAnEnvironmentPassword_Works()
    {
        var service = CreateService(new DevHangarOptions { DataDir = "/data", AdminPassword = Password });

        var session = await service.LogInAsync(Password, CancellationToken.None);

        Assert.True(await service.IsAuthenticatedAsync(session, CancellationToken.None));
    }

    [Fact]
    public async Task IsAuthenticated_WhenTheSessionIsOld_IsFalse()
    {
        var service = await CreateServiceWithPasswordAsync();
        var session = await service.LogInAsync(Password, CancellationToken.None);

        _time.Advance(SessionTokens.Lifetime + TimeSpan.FromMinutes(1));

        Assert.False(await service.IsAuthenticatedAsync(session, CancellationToken.None));
    }

    [Fact]
    public async Task IsAuthenticated_WithAMadeUpToken_IsFalse()
    {
        var service = await CreateServiceWithPasswordAsync();

        Assert.False(await service.IsAuthenticatedAsync("made-up", CancellationToken.None));
        Assert.False(await service.IsAuthenticatedAsync(null, CancellationToken.None));
    }

    [Fact]
    public async Task IsAuthenticated_WhenAuthIsDisabled_IsAlwaysTrue()
    {
        var service = CreateService(new DevHangarOptions { DataDir = "/data", AuthRequired = false });

        Assert.True(await service.IsAuthenticatedAsync(null, CancellationToken.None));
    }

    [Fact]
    public async Task GetStatus_OnAFreshInstall_SaysThePasswordIsNotSet()
    {
        var service = CreateService();

        var status = await service.GetStatusAsync(null, CancellationToken.None);

        Assert.True(status.Required);
        Assert.False(status.PasswordSet);
        Assert.False(status.Authenticated);
    }

    private async Task<AuthService> CreateServiceWithPasswordAsync()
    {
        var service = CreateService();
        await service.InitializeAsync(CancellationToken.None);
        await service.SetUpAsync(_secrets.SetupToken!, Password, CancellationToken.None);

        return service;
    }
}
