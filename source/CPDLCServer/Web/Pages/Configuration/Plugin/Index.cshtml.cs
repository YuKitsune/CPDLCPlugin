using CPDLCServer.Auth;
using CPDLCServer.Infrastructure;
using CPDLCServer.PluginReleases;
using CPDLCServer.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NuGet.Versioning;

namespace CPDLCServer.Web.Pages.Configuration.Plugin;

// The plugin releases from GitHub, and the plugin version that controllers download
public class IndexModel : PageModel
{
    private readonly IServerSettingsProvider _settingsProvider;
    private readonly IPluginReleaseRepository _pluginReleaseRepository;
    private readonly PluginReleaseStatus _status;
    private readonly IUnitOfWorkMediator _mediator;

    public IndexModel(
        IServerSettingsProvider settingsProvider,
        IPluginReleaseRepository pluginReleaseRepository,
        PluginReleaseStatus status,
        IUnitOfWorkMediator mediator)
    {
        _settingsProvider = settingsProvider;
        _pluginReleaseRepository = pluginReleaseRepository;
        _status = status;
        _mediator = mediator;
    }

    public bool DownloadsEnabled { get; private set; }

    public VersionRange Range { get; private set; } = VersionRange.All;

    // True when the range comes from the server version, because the setting is empty
    public bool IsDefaultRange { get; private set; }

    public ActivePluginInfo? ActivePlugin { get; private set; }

    // Newest first
    public PluginRelease[] Releases { get; private set; } = [];

    public PluginReleaseStatus Status => _status;

    public string CurrentServerVersion => ServerVersion.Current.ToNormalizedString();

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public bool IsInRange(PluginRelease release) => Range.Satisfies(NuGetVersion.Parse(release.Version));

    public bool IsActive(PluginRelease release) => release.Version == ActivePlugin?.Version;

    public bool IsActivePluginOutOfRange =>
        ActivePlugin is not null && !Range.Satisfies(NuGetVersion.Parse(ActivePlugin.Version));

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var settings = await _settingsProvider.Load(cancellationToken);
        DownloadsEnabled = settings.PluginDownloadsEnabled;
        IsDefaultRange = string.IsNullOrWhiteSpace(settings.PluginVersionRange);
        Range = PluginVersionRangeFormat.GetEffective(settings.PluginVersionRange, ServerVersion.Current);

        ActivePlugin = await _pluginReleaseRepository.LoadActiveInfo(cancellationToken);

        var releases = await _pluginReleaseRepository.All(cancellationToken);
        Releases = releases.OrderByDescending(r => NuGetVersion.Parse(r.Version)).ToArray();
    }

    public async Task<IActionResult> OnPostCheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _mediator.Send(new RefreshPluginReleasesRequest(), cancellationToken);
            await _mediator.Send(new ActivateDefaultPluginCommand(), cancellationToken);
            StatusMessage = "The plugin releases were checked.";
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            ErrorMessage = $"The plugin releases were not checked: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostActivateAsync(string version, CancellationToken cancellationToken)
    {
        try
        {
            await _mediator.Send(new ActivatePluginCommand(version, User.GetCid()), cancellationToken);
            StatusMessage = $"Plugin version {version} is now active.";
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            ErrorMessage = $"Plugin version {version} was not activated: {ex.Message}";
        }

        return RedirectToPage();
    }
}
