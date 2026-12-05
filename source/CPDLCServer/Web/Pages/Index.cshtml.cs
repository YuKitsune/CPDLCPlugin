using CPDLCServer.PluginReleases;
using CPDLCServer.Settings;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CPDLCServer.Web.Pages;

// The public start page. Controllers download the plugin here.
public class IndexModel : PageModel
{
    private readonly IServerSettingsProvider _settingsProvider;
    private readonly IPluginReleaseRepository _pluginReleaseRepository;

    public IndexModel(IServerSettingsProvider settingsProvider, IPluginReleaseRepository pluginReleaseRepository)
    {
        _settingsProvider = settingsProvider;
        _pluginReleaseRepository = pluginReleaseRepository;
    }

    // Null when downloads are turned off or no plugin is active
    public ActivePluginInfo? ActivePlugin { get; private set; }

    // Null when the release is not in the list of releases
    public PluginRelease? ActiveRelease { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var settings = await _settingsProvider.Load(cancellationToken);
        if (!settings.PluginDownloadsEnabled)
            return;

        ActivePlugin = await _pluginReleaseRepository.LoadActiveInfo(cancellationToken);
        if (ActivePlugin is not null)
            ActiveRelease = await _pluginReleaseRepository.Find(ActivePlugin.Version, cancellationToken);
    }
}
