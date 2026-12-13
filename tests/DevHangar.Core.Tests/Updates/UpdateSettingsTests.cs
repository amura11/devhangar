using DevHangar.Core.Updates;

namespace DevHangar.Core.Tests.Updates;

public class UpdateSettingsTests
{
    [Theory]
    [InlineData(2, 5, 2, true)]
    [InlineData(2, 5, 4, true)]
    [InlineData(2, 5, 5, false)]
    [InlineData(2, 5, 1, false)]
    [InlineData(22, 4, 23, true)]
    [InlineData(22, 4, 3, true)]
    [InlineData(22, 4, 12, false)]
    [InlineData(0, 0, 13, true)]
    public void IsInWindow_HandlesNormalMidnightCrossingAndAllDayWindows(int start, int end, int hour, bool expected)
    {
        var settings = new UpdateSettings(true, true, start, end);

        Assert.Equal(expected, settings.IsInWindow(hour));
    }

    [Fact]
    public void Default_OnlyChecksAndNeverInstallsOnItsOwn()
    {
        Assert.True(UpdateSettings.Default.CheckEnabled);
        Assert.False(UpdateSettings.Default.AutoUpdateEnabled);
    }
}
