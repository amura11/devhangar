using System.Globalization;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed class SshKeygenTool(IProcessRunner processRunner, DevHangarOptions options) : ISshKeyTool
{
    public async Task<SshKeyPair> GenerateAsync(string comment, CancellationToken cancellationToken)
    {
        var directory = CreateWorkDirectory();

        try
        {
            var keyPath = Path.Combine(directory, "key");
            var arguments = new[] { "-q", "-t", "ed25519", "-N", "", "-C", comment, "-f", keyPath };

            await RunAsync(arguments, cancellationToken);

            var privateKey = await File.ReadAllTextAsync(keyPath, cancellationToken);
            var publicKey = await File.ReadAllTextAsync(keyPath + ".pub", cancellationToken);

            return new SshKeyPair(privateKey, publicKey.Trim());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    public async Task<string> DerivePublicKeyAsync(string privateKey, CancellationToken cancellationToken)
    {
        var directory = CreateWorkDirectory();

        try
        {
            var keyPath = Path.Combine(directory, "key");
            SshKeyFile.WritePrivate(keyPath, privateKey);

            // An empty passphrase makes a key that needs one fail instead of prompting.
            var result = await RunAsync(["-y", "-P", "", "-f", keyPath], cancellationToken);

            return result.Trim();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private string CreateWorkDirectory()
    {
        var directory = Path.Combine(options.DataDir, "tmp", $"keygen-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        return directory;
    }

    private async Task<string> RunAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        var log = new StringLogSink();
        var request = new ProcessRequest("ssh-keygen", arguments);
        var result = await processRunner.RunAsync(request, log, cancellationToken);

        if (result.ExitCode != 0)
        {
            var detail = string.Format(CultureInfo.InvariantCulture, "ssh-keygen exited with code {0}. {1}", result.ExitCode, log);

            throw DevHangarException.Invalid($"That is not a usable SSH private key (it must be unencrypted). {detail}");
        }

        return result.Stdout;
    }
}
