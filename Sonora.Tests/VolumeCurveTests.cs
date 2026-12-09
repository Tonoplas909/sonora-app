using Sonora.Appearance.Features;

namespace Sonora.Tests;

public class VolumeCurveTests
{
    [Fact]
    public void Gain_TheEndsOfTheSliderAreSilenceAndFullSignal()
    {
        Assert.Equal(0, VolumeCurve.Gain(0));
        Assert.Equal(1, VolumeCurve.Gain(100));
    }

    [Fact]
    public void Gain_TheMiddleOfTheSliderIsWellBelowHalfTheSignal()
    {
        Assert.Equal(0.125, VolumeCurve.Gain(50), 6);
    }

    [Fact]
    public void Gain_GrowsWithTheSliderAndStaysInRange()
    {
        double previous = -1;
        for (var slider = -10; slider <= 110; slider += 5)
        {
            var gain = VolumeCurve.Gain(slider);
            Assert.InRange(gain, 0, 1);
            Assert.True(gain >= previous);
            previous = gain;
        }
    }
}
