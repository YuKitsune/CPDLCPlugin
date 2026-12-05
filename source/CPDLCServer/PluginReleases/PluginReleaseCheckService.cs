using CPDLCServer.Infrastructure;
using CPDLCServer.Settings;

namespace CPDLCServer.PluginReleases;

/// <summary>
/// Reads the plugin releases from GitHub at the check interval. When no plugin is active, activates the newest stable
/// release in the version range.
/// </summary>
public class PluginReleaseCheckService(
    IUnitOfWorkMediator mediator,
    IServiceScopeFactory serviceScopeFactory,
    ILogger logger)
    : IHostedService, IDisposable
{
#if DEBUG
    readonly TimeSpan _errorInterval = TimeSpan.FromSeconds(5);
#else
    readonly TimeSpan _errorInterval = TimeSpan.FromMinutes(5);
#endif

    // When the downloads are turned off, the time until the service reads the settings again
    readonly TimeSpan _disabledInterval = TimeSpan.FromMinutes(1);

    readonly ILogger _logger = logger.ForContext<PluginReleaseCheckService>();

    CancellationTokenSource? _cancellationTokenSource;
    Task? _task;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (_cancellationTokenSource is not null || _task is not null)
            throw new Exception("Already started");

        _cancellationTokenSource = new CancellationTokenSource();
        _task = DoWork(_cancellationTokenSource.Token);

        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_cancellationTokenSource is null || _task is null)
            throw new Exception("Already stopped");

        await _cancellationTokenSource.CancelAsync();
        await _task;

        _cancellationTokenSource = null;
        _task = null;
    }

    async Task DoWork(CancellationToken stoppingToken)
    {
        _logger.Information("Starting plugin release check service");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // The settings can change while the server is running, so read them each time
                    var settings = await LoadSettings(stoppingToken);
                    if (!settings.PluginDownloadsEnabled)
                    {
                        _logger.Verbose("Plugin downloads are turned off");
                        await Task.Delay(_disabledInterval, stoppingToken);
                        continue;
                    }

                    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                    timeoutCts.CancelAfter(TimeSpan.FromMinutes(5));

                    // The releases are saved before the download, so a failed download does not lose the list
                    await mediator.Send(new RefreshPluginReleasesRequest(), timeoutCts.Token);
                    await mediator.Send(new ActivateDefaultPluginCommand(), timeoutCts.Token);

                    await Task.Delay(TimeSpan.FromHours(settings.PluginReleaseCheckIntervalHours), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Error checking the plugin releases");
                    await Task.Delay(_errorInterval, stoppingToken);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected on shutdown
        }
        catch (Exception exception)
        {
            _logger.Fatal(exception, "PluginReleaseCheckService failed");
        }

        _logger.Information("Stopped plugin release check service");
    }

    // The settings provider is scoped, and this service is a singleton
    async Task<ServerSettings> LoadSettings(CancellationToken cancellationToken)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var settingsProvider = scope.ServiceProvider.GetRequiredService<IServerSettingsProvider>();
        return await settingsProvider.Load(cancellationToken);
    }

    public void Dispose()
    {
        _cancellationTokenSource?.Dispose();
        _task?.Dispose();
    }
}
