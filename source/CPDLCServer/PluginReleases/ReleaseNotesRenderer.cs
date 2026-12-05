using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace CPDLCServer.PluginReleases;

/// <summary>
/// Converts the markdown release notes from GitHub to HTML.
/// The HTML in the markdown is shown as text, and only http, https and mailto links are kept, so that the notes cannot
/// add scripts to the page.
/// </summary>
public static class ReleaseNotesRenderer
{
    static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    static readonly string[] AllowedSchemes = [Uri.UriSchemeHttp, Uri.UriSchemeHttps, Uri.UriSchemeMailto];

    public static string ToHtml(string markdown)
    {
        var document = Markdown.Parse(markdown, Pipeline);

        foreach (var link in document.Descendants<LinkInline>())
        {
            if (!IsAllowedUrl(link.Url))
                link.Url = string.Empty;
        }

        foreach (var autolink in document.Descendants<AutolinkInline>())
        {
            if (!IsAllowedUrl(autolink.Url))
                autolink.Url = string.Empty;
        }

        return document.ToHtml(Pipeline);
    }

    static bool IsAllowedUrl(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && AllowedSchemes.Contains(uri.Scheme);
    }
}
