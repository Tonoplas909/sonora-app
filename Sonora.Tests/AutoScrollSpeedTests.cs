using Sonora.Appearance.Features;

namespace Sonora.Tests;

public class AutoScrollSpeedTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    [InlineData(-12)]
    public void NearTheClick_NothingMoves(double distance) => Assert.Equal(0, AutoScrollSpeed.PixelsPerSecond(distance));

    [Fact]
    public void Below_ScrollsDown_Above_ScrollsUpAsFast()
    {
        Assert.True(AutoScrollSpeed.PixelsPerSecond(60) > 0);
        Assert.Equal(-AutoScrollSpeed.PixelsPerSecond(60), AutoScrollSpeed.PixelsPerSecond(-60));
    }

    [Fact]
    public void ItStartsGently_AndGrowsFasterThanTheDistance()
    {
        Assert.InRange(AutoScrollSpeed.PixelsPerSecond(13), 1, 10);
        Assert.True(AutoScrollSpeed.PixelsPerSecond(300) > 3 * AutoScrollSpeed.PixelsPerSecond(100));
    }
}
