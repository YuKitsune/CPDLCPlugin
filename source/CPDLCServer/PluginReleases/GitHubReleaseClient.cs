using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CPDLCServer.Infrastructure;
using NuGet.Versioning;

namespace CPDLCServer.PluginReleases;

// A GitHub release that has a plugin zip
public record GitHubPluginRelease(
    NuGetVersion Version,
    string TagName,
    string Name,
    string? Notes,
    DateTimeOffset PublishedAt,
    bool IsPrerelease,
    string AssetUrl,
    long AssetSize);

public interface IGitHubReleaseClient
{
    Task<GitHubPluginRelease[]> GetPluginReleases(CancellationToken cancellationToken);
    Task<byte[]> DownloadAsset(string url, CancellationToken cancellationToken);
}

/// <summary>
/// Reads the plugin releases from the GitHub repository, without authentication.
/// GitHub allows 60 requests each hour from one IP address without authentication.
/// </summary>
public class GitHubReleaseClient : IGitHubReleaseClient
{
    public const string RepositoryUrl = "https://github.com/YuKitsune/CPDLCPlugin";
    const string ReleasesUrl = "https://api.github.com/repos/YuKitsune/CPDLCPlugin/releases?per_page=100";

    // The plugin zip is a few MB. The limit stops a wrong asset from filling the memory.
    public const long MaxAssetSize = 50 * 1024 * 1024;

    // A limit on the number of pages, so that a wrong Link header cannot cause an infinite loop
    const int MaxPages = 10;

    readonly HttpClient _httpClient;

    public GitHubReleaseClient()
    {
        _httpClient = new HttpClient();

        // GitHub rejects requests without a User-Agent. The normalised version has no build metadata, because a
        // User-Agent product version cannot contain "+".
        _httpClient.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("CPDLCServer", ServerVersion.Current.ToNormalizedString()));
        _httpClient.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
    }

    public async Task<GitHubPluginRelease[]> GetPluginReleases(CancellationToken cancellationToken)
    {
        var releases = new List<GitHubPluginRelease>();

        string? url = ReleasesUrl;
        for (var page = 0; url is not null && page < MaxPages; page++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var gitHubReleases = await response.Content.ReadFromJsonAsync<GitHubRelease[]>(cancellationToken) ?? [];
            foreach (var gitHubRelease in gitHubReleases)
            {
                var release = ToPluginRelease(gitHubRelease);
                if (release is not null)
                    releases.Add(release);
            }

            url = FindNextPageUrl(response);
        }

        return releases.ToArray();
    }

    public async Task<byte[]> DownloadAsset(string url, CancellationToken cancellationToken)
    {
        // GitHub redirects the asset URL to its storage. HttpClient follows the redirect.
        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength > MaxAssetSize)
            throw new InvalidOperationException($"The plugin zip is larger than {MaxAssetSize / 1024 / 1024} MB");

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var memoryStream = new MemoryStream();

        var buffer = new byte[81920];
        int bytesRead;
        while ((bytesRead = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memoryStream.Length + bytesRead > MaxAssetSize)
                throw new InvalidOperationException($"The plugin zip is larger than {MaxAssetSize / 1024 / 1024} MB");

            memoryStream.Write(buffer, 0, bytesRead);
        }

        return memoryStream.ToArray();
    }

    // Returns null for a draft, for a release without a plugin zip, and for a tag that is not a version
    internal static GitHubPluginRelease? ToPluginRelease(GitHubRelease release)
    {
        if (release.Draft || release.PublishedAt is null)
            return null;

        // The tags have a "v" prefix, for example v1.2.3. The version must have three parts, as SemVer requires.
        var versionText = release.TagName.StartsWith('v') ? release.TagName[1..] : release.TagName;
        if (!NuGetVersion.TryParseStrict(versionText, out var version))
            return null;

        var asset = release.Assets.FirstOrDefault(IsPluginAsset);
        if (asset is null)
            return null;

        return new GitHubPluginRelease(
            version,
            release.TagName,
            string.IsNullOrWhiteSpace(release.Name) ? release.TagName : release.Name,
            release.Body,
            release.PublishedAt.Value,
            release.Prerelease,
            asset.BrowserDownloadUrl,
            asset.Size);
    }

    // The plugin zip is CPDLCPlugin.<version>.zip. The server zip has a different name.
    static bool IsPluginAsset(GitHubAsset asset)
    {
        return asset.Name.StartsWith("CPDLCPlugin", StringComparison.Ordinal) &&
               asset.Name.EndsWith(".zip", StringComparison.Ordinal);
    }

    // GitHub gives the URL of the next page in the Link header, for example: <https://...&page=2>; rel="next"
    static string? FindNextPageUrl(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Link", out var values))
            return null;

        foreach (var link in values.SelectMany(v => v.Split(',')))
        {
            var parts = link.Split(';', StringSplitOptions.TrimEntries);
            if (parts.Length == 2 && parts[1] == "rel=\"next\"")
                return parts[0].Trim('<', '>');
        }

        return null;
    }

    internal record GitHubRelease(
        [property: JsonPropertyName("tag_name")] string TagName,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("body")] string? Body,
        [property: JsonPropertyName("draft")] bool Draft,
        [property: JsonPropertyName("prerelease")] bool Prerelease,
        [property: JsonPropertyName("published_at")] DateTimeOffset? PublishedAt,
        [property: JsonPropertyName("assets")] GitHubAsset[] Assets);

    internal record GitHubAsset(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("browser_download_url")] string BrowserDownloadUrl,
        [property: JsonPropertyName("size")] long Size);
}
