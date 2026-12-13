using DevHangar.Core.Abstractions;
using DevHangar.Core.Idle;
using Microsoft.Extensions.Time.Testing;

namespace DevHangar.Core.Tests.Idle;

public class IdlePolicyTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly IdlePolicy _policy;
    private readonly Guid _id = Guid.NewGuid();

    public IdlePolicyTests()
    {
        _policy = new IdlePolicy(_time);
    }

    [Fact]
    public void ShouldStop_WhenIdleLongEnough_ReturnsTrue()
    {
        var quiet = new ContainerUsage(0.1, 0, 0, 0);

        Assert.False(_policy.ShouldStop(_id, quiet, 10));

        _time.Advance(TimeSpan.FromMinutes(11));

        Assert.True(_policy.ShouldStop(_id, quiet, 10));
    }

    [Fact]
    public void ShouldStop_WhenAnExecIsRunning_ResetsTheClock()
    {
        var quiet = new ContainerUsage(0.1, 0, 0, 0);
        var busy = new ContainerUsage(0.1, 0, 0, 1);
        _policy.ShouldStop(_id, quiet, 10);
        _time.Advance(TimeSpan.FromMinutes(9));

        Assert.False(_policy.ShouldStop(_id, busy, 10));

        _time.Advance(TimeSpan.FromMinutes(9));

        Assert.False(_policy.ShouldStop(_id, quiet, 10));
    }

    [Fact]
    public void ShouldStop_WhenCpuIsHigh_IsNotIdle()
    {
        var hot = new ContainerUsage(50, 0, 0, 0);
        _time.Advance(TimeSpan.FromHours(5));

        Assert.False(_policy.ShouldStop(_id, hot, 1));
    }
}
