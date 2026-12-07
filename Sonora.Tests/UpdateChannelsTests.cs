using System.Text.Json;
using Sonora.Appearance.Features;

namespace Sonora.Tests;

public class UpdateChannelsTests
{
    [Theory]
    [InlineData("beta", "beta")]
    [InlineData("BETA", "beta")]
    [InlineData(" beta ", "beta")]
    [InlineData("stable", "stable")]
    [InlineData("", "stable")]
    [InlineData(null, "stable")]
    [InlineData("nightly", "stable")]
    public void Normalize_OnlyBetaIsBeta(string? input, string expected) =>
        Assert.Equal(expected, UpdateChannels.Normalize(input));

    [Theory]
    [InlineData("1.4.0", "stable")]
    [InlineData("1.5.0-beta.1", "beta")]
    [InlineData("1.5.0-rc.2", "beta")]
    [InlineData("1.5.0+abc123", "stable")]
    [InlineData("1.5.0-beta.1+abc123", "beta")]
    [InlineData("", "stable")]
    [InlineData(null, "stable")]
    public void ChannelOf_AVersionWithAPreReleasePartIsABeta(string? version, string expected) =>
        Assert.Equal(expected, UpdateChannels.ChannelOf(version));

    [Fact]
    public void NewSettings_StartOnStable() =>
        Assert.Equal(UpdateChannels.Stable, new FeatureSettings().UpdateChannel);

    [Fact]
    public void Repair_PutsAnUnknownChannelBackOnStable()
    {
        var f = new FeatureSettings { UpdateChannel = "nightly" };
        f.Repair();
        Assert.Equal(UpdateChannels.Stable, f.UpdateChannel);
    }

    [Fact]
    public void Repair_KeepsBeta()
    {
        var f = new FeatureSettings { UpdateChannel = "beta" };
        f.Repair();
        Assert.Equal(UpdateChannels.Beta, f.UpdateChannel);
    }

    [Fact]
    public void OldSettingsFiles_HaveNoChannelAndStayOnStable()
    {
        var f = JsonSerializer.Deserialize<FeatureSettings>("""{"UpdateCheck":true}""")!;
        f.Repair();
        Assert.Equal(UpdateChannels.Stable, f.UpdateChannel);
    }

    [Fact]
    public void Json_RoundTripKeepsTheChannel()
    {
        var f = new FeatureSettings { UpdateChannel = UpdateChannels.Beta };
        var back = JsonSerializer.Deserialize<FeatureSettings>(JsonSerializer.Serialize(f))!;
        Assert.Equal(UpdateChannels.Beta, back.UpdateChannel);
    }
}
