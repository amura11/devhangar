using DevHangar.Core.Updates;

namespace DevHangar.Core.Tests.Fakes;

public sealed class FakeRegistryClient : IRegistryClient
{
    public string? Digest { get; set; } = "sha256:old";

    public bool Throws { get; set; }

    public Task<string?> GetDigestAsync(ImageReference image, CancellationToken cancellationToken)
    {
        if (Throws)
        {
            throw new HttpRequestException("connection refused");
        }

        return Task.FromResult(Digest);
    }
}
