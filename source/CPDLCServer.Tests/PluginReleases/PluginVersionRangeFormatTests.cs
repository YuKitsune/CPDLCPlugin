using CPDLCServer.PluginReleases;
using NuGet.Versioning;

namespace CPDLCServer.Tests.PluginReleases;

public class PluginVersionRangeFormatTests
{
    [Theory]
    [InlineData("1.4.2", "1.0.0", true)]
    [InlineData("1.4.2", "1.9.3", true)]
    [InlineData("1.4.2", "1.5.0-rc.1", true)]
    [InlineData("1.4.2", "0.9.0", false)]
    [InlineData("1.4.2", "2.0.0", false)]
    [InlineData("1.4.2", "2.0.0-beta.1", false)]
    public void GetDefault_HasTheSameMajorVersion(string serverVersion, string pluginVersion, bool expected)
    {
        // Act
        var range = PluginVersionRangeFormat.GetDefault(NuGetVersion.Parse(serverVersion));

        // Assert
        Assert.Equal(expected, range.Satisfies(NuGetVersion.Parse(pluginVersion)));
    }

    [Theory]
    [InlineData("0.5.1", "0.5.0", true)]
    [InlineData("0.5.1", "0.5.9", true)]
    [InlineData("0.5.1", "0.4.9", false)]
    [InlineData("0.5.1", "0.6.0", false)]
    [InlineData("0.5.1", "0.6.0-rc.1", false)]
    [InlineData("0.5.1", "1.0.0", false)]
    public void GetDefault_ForZeroMajorVersion_HasTheSameMinorVersion(string serverVersion, string pluginVersion, bool expected)
    {
        // Act
        var range = PluginVersionRangeFormat.GetDefault(NuGetVersion.Parse(serverVersion));

        // Assert
        Assert.Equal(expected, range.Satisfies(NuGetVersion.Parse(pluginVersion)));
    }

    [Fact]
    public void GetEffective_UsesTheConfiguredRange()
    {
        // Act
        var range = PluginVersionRangeFormat.GetEffective("[1.2.0, 1.3.0)", NuGetVersion.Parse("1.0.0"));

        // Assert
        Assert.True(range.Satisfies(NuGetVersion.Parse("1.2.5")));
        Assert.False(range.Satisfies(NuGetVersion.Parse("1.3.0")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void GetEffective_WithoutAConfiguredRange_UsesTheDefaultRange(string? configuredRange)
    {
        // Arrange
        var serverVersion = NuGetVersion.Parse("1.4.2");

        // Act
        var range = PluginVersionRangeFormat.GetEffective(configuredRange, serverVersion);

        // Assert
        Assert.Equal(PluginVersionRangeFormat.GetDefault(serverVersion), range);
    }

    [Theory]
    [InlineData("[1.2.0, 2.0.0)", true)]
    [InlineData("1.2.0", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    [InlineData("not a range", false)]
    public void Attribute_AcceptsAVersionRangeOrNothing(string? range, bool expected)
    {
        // Act & Assert
        Assert.Equal(expected, new PluginVersionRangeAttribute().IsValid(range));
    }
}
