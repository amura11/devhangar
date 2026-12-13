using DevHangar.Core.Infrastructure;

namespace DevHangar.Core.Tests.Infrastructure;

public class GitStatusParsingTests
{
    [Fact]
    public void ParseStatus_WithAheadBehindAndChanges_ReadsEveryIndicator()
    {
        var output = "# branch.oid abc\n# branch.head feature\n# branch.upstream origin/feature\n# branch.ab +2 -3\n1 .M N... 100644 100644 100644 a b file.txt\n";

        var status = GitCliClient.ParseStatus(output);

        Assert.Equal("feature", status.Branch);
        Assert.Equal(2, status.Ahead);
        Assert.Equal(3, status.Behind);
        Assert.True(status.IsDirty);
        Assert.True(status.HasUpstream);
    }

    [Fact]
    public void ParseStatus_WithCleanTreeAndNoUpstream_ReportsCleanWithoutCounts()
    {
        var status = GitCliClient.ParseStatus("# branch.oid abc\n# branch.head main\n");

        Assert.False(status.IsDirty);
        Assert.False(status.HasUpstream);
        Assert.Equal(0, status.Ahead);
    }

    [Fact]
    public void ParseStatus_WithDetachedHead_HasNoBranchName()
    {
        var status = GitCliClient.ParseStatus("# branch.oid abc\n# branch.head (detached)\n");

        Assert.Null(status.Branch);
    }

    [Fact]
    public void ParseFingerprint_ReadsTheShaFromKeygenOutputAndTypeFromTheKeyscanLine()
    {
        var key = KnownHostsFile.ParseFingerprint("github.com ssh-ed25519 AAAAC3", "256 SHA256:abc123 github.com (ED25519)\n");

        Assert.Equal("SHA256:abc123", key.Fingerprint);
        Assert.Equal("ssh-ed25519", key.KeyType);
    }
}
