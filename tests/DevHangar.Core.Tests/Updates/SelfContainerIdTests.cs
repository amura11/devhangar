using DevHangar.Core.Updates;

namespace DevHangar.Core.Tests.Updates;

public class SelfContainerIdTests
{
    private const string Id = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    [Fact]
    public void Detect_ReadsTheIdFromTheContainerDirectoryInMountInfo()
    {
        string[] lines =
        [
            "1 2 0:1 / / rw - overlay overlay rw",
            $"500 499 8:1 /var/lib/docker/containers/{Id}/hostname /etc/hostname rw - ext4 /dev/sda1 rw",
        ];

        Assert.Equal(Id, SelfContainerId.Detect(lines, "short"));
    }

    [Fact]
    public void Detect_WithoutMountInfo_FallsBackToTheHostname()
    {
        Assert.Equal("abc123", SelfContainerId.Detect([], "abc123"));
        Assert.Null(SelfContainerId.Detect([], null));
    }
}
