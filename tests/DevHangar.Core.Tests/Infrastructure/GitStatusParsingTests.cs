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
        Assert.Equal(1, status.ChangedFileCount);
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
    public void ParseStatus_WithChangedAndUntrackedFiles_CountsEveryFile()
    {
        var output = "# branch.head main\n1 .M N... 100644 100644 100644 a b one.txt\n1 M. N... 100644 100644 100644 a b two.txt\n? three.txt\n";

        var status = GitCliClient.ParseStatus(output);

        Assert.Equal(3, status.ChangedFileCount);
    }

    [Fact]
    public void ParseLastCommit_ReadsShaSubjectAndCommitTime()
    {
        var output = "52ec0243e874dd7c7724bf8cbc53a2b726d2bbf2\u001fHint at credentials\u001f2026-12-20T05:13:01+00:00\n";

        var commit = GitCliClient.ParseLastCommit(output);

        Assert.NotNull(commit);
        Assert.Equal("52ec0243e874dd7c7724bf8cbc53a2b726d2bbf2", commit.Sha);
        Assert.Equal("Hint at credentials", commit.Subject);
        Assert.Equal(new DateTimeOffset(2026, 12, 20, 5, 13, 1, TimeSpan.Zero), commit.CommittedAt);
    }

    [Fact]
    public void ParseLastCommit_WithNoOutput_ReturnsNull()
    {
        var commit = GitCliClient.ParseLastCommit("");

        Assert.Null(commit);
    }

    [Fact]
    public void ParseFingerprint_ReadsTheShaFromKeygenOutputAndTypeFromTheKeyscanLine()
    {
        var key = KnownHostsFile.ParseFingerprint("github.com ssh-ed25519 AAAAC3", "256 SHA256:abc123 github.com (ED25519)\n");

        Assert.Equal("SHA256:abc123", key.Fingerprint);
        Assert.Equal("ssh-ed25519", key.KeyType);
    }
}
