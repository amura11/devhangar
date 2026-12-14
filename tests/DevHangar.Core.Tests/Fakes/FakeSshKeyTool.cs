using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeSshKeyTool : ISshKeyTool
{
    public bool RejectKeys { get; set; }

    public string? LastComment { get; private set; }

    public string PublicKeyToGenerate { get; set; } = "ssh-ed25519 AAAA generated";

    public Task<SshKeyPair> GenerateAsync(string comment, CancellationToken cancellationToken)
    {
        LastComment = comment;

        return Task.FromResult(new SshKeyPair("PRIVATE-GENERATED", PublicKeyToGenerate));
    }

    public Task<string> DerivePublicKeyAsync(string privateKey, CancellationToken cancellationToken)
    {
        if (RejectKeys)
        {
            throw DevHangarException.Invalid("That is not a usable SSH private key.");
        }

        return Task.FromResult("ssh-ed25519 AAAA derived");
    }
}
