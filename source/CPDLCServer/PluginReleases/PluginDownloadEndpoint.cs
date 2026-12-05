using CPDLCServer.Settings;
using Microsoft.Net.Http.Headers;

namespace CPDLCServer.PluginReleases;

// Sends the active plugin zip to a controller, and counts the download
public static class PluginDownloadEndpoint
{
    public static async Task<IResult> Handle(
        HttpContext context,
        IServerSettingsProvider settingsProvider,
        IPluginReleaseRepository pluginReleaseRepository,
        CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.Load(cancellationToken);
        if (!settings.PluginDownloadsEnabled)
            return Results.NotFound();

        var activePlugin = await pluginReleaseRepository.LoadActivePackage(cancellationToken);
        if (activePlugin is null)
            return Results.NotFound();

        await pluginReleaseRepository.IncrementDownloadCount(activePlugin.Value.Version, cancellationToken);

        context.Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";

        return Results.File(activePlugin.Value.Package, "application/zip", $"CPDLCPlugin.{activePlugin.Value.Version}.zip");
    }
}
