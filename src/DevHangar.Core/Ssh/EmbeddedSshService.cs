using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using DevHangar.Core.Abstractions;
using DevHangar.Core.Infrastructure;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DevHangar.Core.Ssh;

/// <summary>
/// Runs the built-in SSH server (design: PORTABLE_DEPLOYMENT.md §3.3) for as long as DevHangar runs, and starts it
/// again if it stops. It is a separate sshd from the host's, listening on its own port.
/// </summary>
public sealed class EmbeddedSshService(
    DevHangarOptions options,
    IProcessRunner processRunner,
    ISshKeyTool keyTool,
    SshServerStatus status,
    ILogger<EmbeddedSshService> logger) : BackgroundService
{
    private static readonly TimeSpan RestartDelay = TimeSpan.FromSeconds(5);

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The server is restarted after any failure; the failure is logged and shown in the UI.")]
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (options.SshPort <= 0)
        {
            logger.LogInformation("The built-in SSH server is turned off (DEVHANGAR_SSH_PORT=0)");

            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var configPath = await PrepareAsync(stoppingToken);

                await RunServerAsync(configPath, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Win32Exception exception)
            {
                status.Error = $"sshd was not found at {options.SshdPath}";
                logger.LogWarning(exception, "The built-in SSH server cannot start: sshd was not found at {Path}", options.SshdPath);

                return;
            }
            catch (Exception exception)
            {
                status.Error = exception.Message;
                logger.LogError(exception, "The built-in SSH server failed");
            }

            status.Running = false;

            await DelayAsync(stoppingToken);
        }

        status.Running = false;
    }

    private async Task<string> PrepareAsync(CancellationToken cancellationToken)
    {
        var directory = SshdConfig.DirectoryFor(options);
        Directory.CreateDirectory(directory);

        var hostKeyPath = Path.Combine(directory, SshdConfig.HostKeyFileName);

        if (!File.Exists(hostKeyPath))
        {
            await CreateHostKeyAsync(hostKeyPath, cancellationToken);
        }

        status.HostKeyFingerprint = await ReadHostKeyFingerprintAsync(hostKeyPath + ".pub", cancellationToken);

        var configPath = Path.Combine(directory, SshdConfig.ConfigFileName);
        await File.WriteAllTextAsync(configPath, SshdConfig.Build(options), cancellationToken);

        return configPath;
    }

    /// <summary>
    /// Made once and kept in the data directory, so the fingerprint does not change when DevHangar updates.
    /// </summary>
    private async Task CreateHostKeyAsync(string hostKeyPath, CancellationToken cancellationToken)
    {
        logger.LogInformation("Creating the SSH host key");

        var pair = await keyTool.GenerateAsync("devhangar-host", cancellationToken);

        SshKeyFile.WritePrivate(hostKeyPath, pair.PrivateKey);
        await File.WriteAllTextAsync(hostKeyPath + ".pub", pair.PublicKey + "\n", cancellationToken);
    }

    private static async Task<string?> ReadHostKeyFingerprintAsync(string publicKeyPath, CancellationToken cancellationToken)
    {
        if (!File.Exists(publicKeyPath))
        {
            return null;
        }

        var line = await File.ReadAllTextAsync(publicKeyPath, cancellationToken);

        return AuthorizedKeyParser.TryParse(line, out var key) ? key.Fingerprint : null;
    }

    private async Task RunServerAsync(string configPath, CancellationToken cancellationToken)
    {
        logger.LogInformation("Starting the built-in SSH server on port {Port}", options.SshPort);

        status.Error = null;
        status.Running = true;

        var request = new ProcessRequest(options.SshdPath, ["-D", "-e", "-f", configPath]);
        var result = await processRunner.RunAsync(request, new LoggerLogSink(logger), cancellationToken);

        status.Running = false;
        status.Error = $"sshd exited with code {result.ExitCode}";
        logger.LogWarning("The built-in SSH server exited with code {ExitCode}", result.ExitCode);
    }

    private static async Task DelayAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(RestartDelay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Shutting down.
        }
    }
}
