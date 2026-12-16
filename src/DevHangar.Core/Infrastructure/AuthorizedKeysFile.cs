using DevHangar.Core.Ssh;

namespace DevHangar.Core.Infrastructure;

/// <summary>
/// The authorized_keys file of the built-in SSH server, in the data directory. The file is the only record: a
/// key's name is the comment on its line, so the file can also be edited by hand.
/// </summary>
public sealed class AuthorizedKeysFile(DevHangarOptions options) : IAuthorizedKeys, IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<IReadOnlyList<AuthorizedKey>> ListAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            return await ReadAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task AddAsync(AuthorizedKey key, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var keys = (await ReadAsync(cancellationToken)).ToList();
            keys.Add(key);

            await WriteAsync(keys, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> RemoveAsync(string id, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            var keys = (await ReadAsync(cancellationToken)).ToList();
            var removed = keys.RemoveAll(key => key.Id == id);

            if (removed == 0)
            {
                return false;
            }

            await WriteAsync(keys, cancellationToken);

            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _gate.Dispose();
    }

    private string FilePath()
    {
        return Path.Combine(SshdConfig.DirectoryFor(options), SshdConfig.AuthorizedKeysFileName);
    }

    private async Task<IReadOnlyList<AuthorizedKey>> ReadAsync(CancellationToken cancellationToken)
    {
        var path = FilePath();

        if (!File.Exists(path))
        {
            return [];
        }

        var lines = await File.ReadAllLinesAsync(path, cancellationToken);
        var keys = new List<AuthorizedKey>();

        foreach (var line in lines)
        {
            if (AuthorizedKeyParser.TryParse(line, out var key))
            {
                keys.Add(key);
            }
        }

        return keys;
    }

    /// <summary>
    /// Writes a new file and moves it into place, so sshd never reads half a file.
    /// </summary>
    private async Task WriteAsync(IReadOnlyList<AuthorizedKey> keys, CancellationToken cancellationToken)
    {
        var path = FilePath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var temporary = path + ".tmp";
        var text = string.Concat(keys.Select(key => key.Line + "\n"));

        await File.WriteAllTextAsync(temporary, text, cancellationToken);

        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        File.Move(temporary, path, overwrite: true);
    }
}
