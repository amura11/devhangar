using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed class KnownHostsFile(IProcessRunner processRunner, DevHangarOptions options) : IKnownHosts, IDisposable
{
    private const int ScanTimeoutSeconds = 10;

    private readonly SemaphoreSlim _writeLock = new(1, 1);

    private string KnownHostsPath => Path.Combine(options.DataDir, "ssh", "known_hosts");

    public async Task<bool> IsTrustedAsync(string host, int port, CancellationToken cancellationToken)
    {
        if (!File.Exists(KnownHostsPath))
        {
            return false;
        }

        var arguments = new List<string> { "-F", HostPattern(host, port), "-f", KnownHostsPath };
        var result = await processRunner.RunAsync(new ProcessRequest("ssh-keygen", arguments), new StringLogSink(), cancellationToken);

        return result.ExitCode == 0;
    }

    public async Task<IReadOnlyList<HostKey>> ScanAsync(string host, int port, CancellationToken cancellationToken)
    {
        var arguments = new List<string>
        {
            "-T", ScanTimeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "-p", port.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "-t", "ed25519,ecdsa,rsa",
            host,
        };

        var result = await processRunner.RunAsync(new ProcessRequest("ssh-keyscan", arguments), new StringLogSink(), cancellationToken);
        var lines = result.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var keyLines = lines.Where(line => !line.StartsWith('#')).ToList();

        if (keyLines.Count == 0)
        {
            throw DevHangarException.Invalid($"Could not reach {host}:{port} to read its SSH host key.");
        }

        var keys = new List<HostKey>();

        foreach (var line in keyLines)
        {
            keys.Add(await DescribeAsync(line, cancellationToken));
        }

        return keys;
    }

    public async Task AddAsync(IReadOnlyList<HostKey> keys, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(KnownHostsPath)!);
            var lines = keys.Select(key => key.Line);

            await File.AppendAllLinesAsync(KnownHostsPath, lines, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public void Dispose()
    {
        _writeLock.Dispose();
    }

    private static string HostPattern(string host, int port)
    {
        return port == 22 ? host : $"[{host}]:{port}";
    }

    private async Task<HostKey> DescribeAsync(string keyscanLine, CancellationToken cancellationToken)
    {
        var scratchDirectory = Path.Combine(options.DataDir, "tmp");
        Directory.CreateDirectory(scratchDirectory);
        var scratchFile = Path.Combine(scratchDirectory, $"hostkey-{Guid.NewGuid():N}.pub");

        try
        {
            await File.WriteAllTextAsync(scratchFile, keyscanLine + "\n", cancellationToken);

            var arguments = new List<string> { "-l", "-E", "sha256", "-f", scratchFile };
            var result = await processRunner.RunAsync(new ProcessRequest("ssh-keygen", arguments), new StringLogSink(), cancellationToken);

            return ParseFingerprint(keyscanLine, result.Stdout);
        }
        finally
        {
            File.Delete(scratchFile);
        }
    }

    /// <summary>
    /// ssh-keygen -l prints "256 SHA256:abc host (ED25519)". The key type comes from the keyscan line itself.
    /// </summary>
    public static HostKey ParseFingerprint(string keyscanLine, string keygenOutput)
    {
        var fingerprint = keygenOutput.Split(' ', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1);
        var keyType = keyscanLine.Split(' ', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1);

        if (fingerprint is null || keyType is null)
        {
            throw new DevHangarException("Could not read the SSH host key fingerprint.");
        }

        return new HostKey(keyType, fingerprint, keyscanLine);
    }
}
