using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Ssh;

public sealed class SshServerService(
    DevHangarOptions options,
    IAuthorizedKeys authorizedKeys,
    ISshKeyTool keyTool,
    SshServerStatus status) : ISshServerService
{
    public const string DefaultAlias = "devhangar";

    public async Task<SshServerInfo> GetInfoAsync(CancellationToken cancellationToken)
    {
        var keys = await authorizedKeys.ListAsync(cancellationToken);

        return new SshServerInfo(
            options.SshPort > 0,
            status.Running,
            status.Error,
            options.SshPort,
            Environment.UserName,
            DefaultAlias,
            status.HostKeyFingerprint,
            keys);
    }

    public async Task<AuthorizedKey> AddKeyAsync(string label, string publicKey, CancellationToken cancellationToken)
    {
        var withLabel = ApplyLabel(publicKey, label);

        if (!AuthorizedKeyParser.TryParse(withLabel, out var key))
        {
            throw DevHangarException.Invalid("That is not a public key. Paste the line from your .pub file, for example ssh-ed25519 AAAA... name.");
        }

        await EnsureNotAlreadyAuthorizedAsync(key, cancellationToken);
        await authorizedKeys.AddAsync(key, cancellationToken);

        return key;
    }

    public async Task<GeneratedClientKey> GenerateKeyAsync(string label, CancellationToken cancellationToken)
    {
        var name = string.IsNullOrWhiteSpace(label) ? "my computer" : label.Trim();
        var pair = await keyTool.GenerateAsync(name, cancellationToken);
        var key = await AddKeyAsync(name, pair.PublicKey, cancellationToken);

        return new GeneratedClientKey(key, pair.PrivateKey);
    }

    public async Task RemoveKeyAsync(string id, CancellationToken cancellationToken)
    {
        var removed = await authorizedKeys.RemoveAsync(id, cancellationToken);

        if (!removed)
        {
            throw DevHangarException.NotFound("That key is not authorized.");
        }
    }

    /// <summary>
    /// A name typed in the UI replaces whatever comment the pasted key came with.
    /// </summary>
    private static string ApplyLabel(string publicKey, string label)
    {
        var parts = (publicKey ?? "").Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2 || string.IsNullOrWhiteSpace(label))
        {
            return publicKey ?? "";
        }

        return $"{parts[0]} {parts[1]} {label.Trim()}";
    }

    private async Task EnsureNotAlreadyAuthorizedAsync(AuthorizedKey key, CancellationToken cancellationToken)
    {
        var existing = await authorizedKeys.ListAsync(cancellationToken);

        if (existing.Any(other => other.Id == key.Id))
        {
            throw DevHangarException.Conflict("That key is already authorized.");
        }
    }
}
