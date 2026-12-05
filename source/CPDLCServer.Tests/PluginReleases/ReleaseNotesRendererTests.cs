using CPDLCServer.PluginReleases;

namespace CPDLCServer.Tests.PluginReleases;

public class ReleaseNotesRendererTests
{
    [Fact]
    public void ToHtml_ConvertsMarkdown()
    {
        // Act
        var html = ReleaseNotesRenderer.ToHtml("## Changes\n\n- Fixed **a bug**");

        // Assert
        Assert.Contains("<h2", html);
        Assert.Contains("<li>Fixed <strong>a bug</strong></li>", html);
    }

    [Fact]
    public void ToHtml_KeepsWebLinks()
    {
        // Act
        var html = ReleaseNotesRenderer.ToHtml("[PR](https://github.com/YuKitsune/CPDLCPlugin/pull/86)");

        // Assert
        Assert.Contains("href=\"https://github.com/YuKitsune/CPDLCPlugin/pull/86\"", html);
    }

    [Fact]
    public void ToHtml_RemovesScriptLinks()
    {
        // Act
        var html = ReleaseNotesRenderer.ToHtml("[click](javascript:alert(1))");

        // Assert
        Assert.DoesNotContain("javascript:", html);
    }

    [Fact]
    public void ToHtml_ShowsHtmlAsText()
    {
        // Act
        var html = ReleaseNotesRenderer.ToHtml("<script>alert(1)</script>");

        // Assert
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
    }
}
