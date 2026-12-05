using CPDLCServer.PluginReleases;
using NuGet.Versioning;

namespace CPDLCServer.Tests.PluginReleases;

public class GitHubReleaseClientTests
{
    static readonly GitHubReleaseClient.GitHubAsset PluginAsset =
        new("CPDLCPlugin.1.2.3.zip", "https://github.com/YuKitsune/CPDLCPlugin/releases/download/v1.2.3/CPDLCPlugin.1.2.3.zip", 1000);

    static readonly GitHubReleaseClient.GitHubAsset ServerAsset =
        new("CPDLCServer.1.2.3.zip", "https://github.com/YuKitsune/CPDLCPlugin/releases/download/v1.2.3/CPDLCServer.1.2.3.zip", 2000);

    [Fact]
    public void ToPluginRelease_ReadsARelease()
    {
        // Arrange
        var publishedAt = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var release = CreateRelease("v1.2.3", publishedAt: publishedAt, assets: [ServerAsset, PluginAsset]);

        // Act
        var pluginRelease = GitHubReleaseClient.ToPluginRelease(release);

        // Assert
        Assert.NotNull(pluginRelease);
        Assert.Equal(NuGetVersion.Parse("1.2.3"), pluginRelease.Version);
        Assert.Equal("v1.2.3", pluginRelease.TagName);
        Assert.Equal("Release 1.2.3", pluginRelease.Name);
        Assert.Equal("Notes", pluginRelease.Notes);
        Assert.Equal(publishedAt, pluginRelease.PublishedAt);
        Assert.Equal(PluginAsset.BrowserDownloadUrl, pluginRelease.AssetUrl);
        Assert.Equal(PluginAsset.Size, pluginRelease.AssetSize);
    }

    [Fact]
    public void ToPluginRelease_ReadsAPreRelease()
    {
        // Arrange
        var release = CreateRelease("v1.3.0-rc.1", prerelease: true);

        // Act
        var pluginRelease = GitHubReleaseClient.ToPluginRelease(release);

        // Assert
        Assert.NotNull(pluginRelease);
        Assert.Equal(NuGetVersion.Parse("1.3.0-rc.1"), pluginRelease.Version);
        Assert.True(pluginRelease.IsPrerelease);
    }

    [Fact]
    public void ToPluginRelease_SkipsADraft()
    {
        // Arrange
        var release = CreateRelease("v1.2.3", draft: true);

        // Act & Assert
        Assert.Null(GitHubReleaseClient.ToPluginRelease(release));
    }

    [Fact]
    public void ToPluginRelease_SkipsAReleaseWithoutAPluginZip()
    {
        // Arrange
        var release = CreateRelease("v1.2.3", assets: [ServerAsset]);

        // Act & Assert
        Assert.Null(GitHubReleaseClient.ToPluginRelease(release));
    }

    [Theory]
    [InlineData("latest")]
    [InlineData("v1")]
    [InlineData("release-1.2.3")]
    public void ToPluginRelease_SkipsATagThatIsNotAVersion(string tagName)
    {
        // Arrange
        var release = CreateRelease(tagName);

        // Act & Assert
        Assert.Null(GitHubReleaseClient.ToPluginRelease(release));
    }

    [Fact]
    public void ToPluginRelease_WithoutAName_UsesTheTagName()
    {
        // Arrange
        var release = CreateRelease("v1.2.3") with { Name = "" };

        // Act
        var pluginRelease = GitHubReleaseClient.ToPluginRelease(release);

        // Assert
        Assert.NotNull(pluginRelease);
        Assert.Equal("v1.2.3", pluginRelease.Name);
    }

    static GitHubReleaseClient.GitHubRelease CreateRelease(
        string tagName,
        bool draft = false,
        bool prerelease = false,
        DateTimeOffset? publishedAt = null,
        GitHubReleaseClient.GitHubAsset[]? assets = null)
    {
        return new GitHubReleaseClient.GitHubRelease(
            tagName,
            "Release 1.2.3",
            "Notes",
            draft,
            prerelease,
            draft ? null : publishedAt ?? DateTimeOffset.UnixEpoch,
            assets ?? [PluginAsset]);
    }
}
