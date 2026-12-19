using System.IO;
using System.Windows.Forms;
using CommunityToolkit.Mvvm.Messaging;
using CPDLCPlugin.Configuration;
using CPDLCPlugin.Extensions;
using CPDLCPlugin.LabelItems;
using CPDLCPlugin.Messages;
using CPDLCPlugin.Server;
using CPDLCPlugin.Windows;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using vatsys;
using vatsys.Plugin;
using VatSysExtensions;
using VatSysExtensions.Core;
using VatSysExtensions.Core.BackgroundWork;
using VatSysExtensions.Hosting;
using VatSysExtensions.MediatR;
using VatSysExtensions.Messaging;
using VatSysExtensions.Windows;

namespace CPDLCPlugin;

// TODO: Complex variable entry (popups and validation)
// TODO: Text message fallback
// TODO: window frame styling
// TODO: ADS-C

/// <summary>
/// The vatSys extension. The vatSys Extension Host starts and stops it while vatSys runs. The plugin build runs it as
/// a normal vatSys plugin (see <c>Plugin</c>).
/// </summary>
public class Extension : IExtension, ILabelItemProvider, IStripItemProvider, IRecipient<DialogueChangedNotification>, IRecipient<ConnectedAircraftChanged>
{
#if DEBUG
    public const string Name = "CPDLC Plugin - Debug";
#else
    public const string Name = "CPDLC Plugin";
#endif

    /// <summary>
    /// The name that other plugins use to send messages to this extension. See <see cref="CpdlcMessages"/>. Keep it the
    /// same as the ID in extension.json.
    /// </summary>
    public const string MailboxName = "dev.eoinmotherway.cpdlc";

    // The actions that undo the start, in the opposite sequence of the start
    readonly Stack<Action> _stopActions = new();

    // Sends the CPDLC logs to the Extension Manager too
    readonly MicrosoftLoggerSink _logSink = new();

    CpdlcStatusLabelItemProvider _cpdlcStatusProvider = null!;
    TextStatusLabelItemProvider _textStatusProvider = null!;

    IErrorWindow _errorWindow = null!;
    WorkQueue _workQueue = null!;

    // 1 if a rebuild of the CPDLC status label items is in the work queue, and 0 if not
    int _isLabelRebuildQueued;

    PluginConfiguration? _configuration;

    BackgroundTask? _ndaRecalculationWorker;

    ToolStripMenuItem? _installationMenuItem;
    bool _labelsInstalled;

    const string InstallMenuLabel = "Install label items";
    const string UninstallMenuLabel = "Uninstall label items";

    IServiceProvider ServiceProvider { get; set; } = null!;

    public SignalRConnectionManager? ConnectionManager { get; set; }

    // The service collection already contains the logging services and ExtensionContext
    public void ConfigureExtension(IServiceCollection services, ExtensionContext context)
    {
        var configuration = LoadConfiguration(context);
        var fileLogger = CreateFileLogger(configuration);

        services
            .AddSingleton(configuration)
            .AddSingleton(_ => ConfigureLogger(configuration, fileLogger))
            // The Microsoft logs (for example, from the work queue) go to the log file. The service provider disposes
            // the file logger after the services that use it, and the dispose closes the log file.
            .AddLogging(builder => builder.AddSerilog(fileLogger, dispose: true))
            .AddErrorWindow(Name)
            .AddWindowManager()
            .AddWorkQueue()
            .AddPluginMessenger(MailboxName)
            .AddSingleton(this) // TODO: Ick... Whatever we're relying on this for, move it into a separate service please.
            .AddSingleton<IServerConnection, PluginServerConnection>()
            .AddSingleton<AuthenticationStore>()
            .AddSingleton<PluginAuthenticator>()
            .AddSingleton<IJurisdictionChecker, JurisdictionChecker>()
            .AddSingleton<IFlightDataProvider, VatSysFlightDataProvider>()
            .AddSingleton<AircraftConnectionStore>()
            .AddSingleton<AcarsStationStore>()
            .AddSingleton<AdscContractStore>()
            .AddSingleton<AdscReportStore>()
            .AddSingleton<AdscTrackDisplay>()
            .AddSingleton<DialogueStore>()
            .AddSingleton<SuspendedMessageStore>()
            .AddSingleton<WindowEvents>()
            .AddSingleton<CpdlcStatusLabelItemProvider>()
            .AddSingleton(_ => CacheLabelColours())
            .AddMediatR(c => c.RegisterServicesFromAssemblies(typeof(Extension).Assembly));
    }

    public Task StartAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        ServiceProvider = serviceProvider;

        // The service provider disposes the loggers after the extension is stopped. When it disposes the file logger,
        // the log file closes.
        Log.Logger = serviceProvider.GetRequiredService<ILogger>();
        _stopActions.Push(() => Log.Logger = Serilog.Core.Logger.None);

        // The extension host disposes the Microsoft loggers after the extension is stopped
        _logSink.SetLogger(serviceProvider
            .GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()
            .CreateLogger(Name));
        _stopActions.Push(() => _logSink.SetLogger(null));

        var configuration = serviceProvider.GetRequiredService<PluginConfiguration>();
        _configuration = configuration;

        _errorWindow = serviceProvider.GetRequiredService<IErrorWindow>();
        _workQueue = serviceProvider.GetRequiredService<WorkQueue>();
        _cpdlcStatusProvider = serviceProvider.GetRequiredService<CpdlcStatusLabelItemProvider>();
        _textStatusProvider = new TextStatusLabelItemProvider(serviceProvider.GetRequiredService<ColourCache>(), _errorWindow);

        _stopActions.Push(serviceProvider.GetRequiredService<WindowManager>().CloseAll);

        EnsureDpiAwareness();

        ApplyAdscTrackPatches();
        ApplyFakeAdscReportPatch();
        ApplyStripItemClickPatch();

        AddToolbarItems();

        CheckXmlInstallation();

        Network.Connected += NetworkConnected;
        Network.Disconnected += NetworkDisconnected;
        _stopActions.Push(() =>
        {
            Network.Connected -= NetworkConnected;
            Network.Disconnected -= NetworkDisconnected;
        });

        WeakReferenceMessenger.Default.Register<DialogueChangedNotification>(this);
        WeakReferenceMessenger.Default.Register<ConnectedAircraftChanged>(this);
        _stopActions.Push(() => WeakReferenceMessenger.Default.UnregisterAll(this));

        // The extension host removes the callback and the providers when the extension stops
        serviceProvider.GetRequiredService<IVatSysEvents>().SubscribeToFdrUpdates(OnFDRUpdate);
        var customItemRegistry = serviceProvider.GetRequiredService<ICustomItemRegistry>();
        customItemRegistry.Register((ILabelItemProvider)this);
        customItemRegistry.Register((IStripItemProvider)this);

        StartPluginMessenger();

        // The extension can start after vatSys connected to VATSIM (for example, after a reload). Then Network.Connected
        // does not occur.
        if (Network.IsConnected)
            NetworkConnected(this, EventArgs.Empty);

        // Check the saved token, so that the SETUP window shows the user.
        // The server can be unavailable when vatSys starts, so a failure is not an error.
        _workQueue.Enqueue(async cancellationToken =>
        {
            try
            {
                var mediator = ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new CheckAuthenticationRequest(configuration.ServerEndpoint), cancellationToken);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to check the authentication with the CPDLC server");
            }
        });

        return Task.CompletedTask;
    }

    // Undo all that StartAsync did. After the extension is stopped, the extension host disposes the services. So the messenger
    // closes its mailbox, the work queue stops, and the logger closes the log file.
    public async Task StopAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        try
        {
            // Disconnect while the services and the logger are available
            await StopNdaRecalculationWorker();

            var mediator = ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new DisconnectRequest(), cancellationToken);
        }
        finally
        {
            while (_stopActions.Count > 0)
                _stopActions.Pop()();
        }
    }

    static PluginConfiguration LoadConfiguration(ExtensionContext context) =>
        ConfigurationLoader.Load(Path.GetDirectoryName(context.AssemblyPath)!);

    // The log file. The CPDLC logs and the Microsoft logs (for example, from the work queue) go to it.
    static ILogger CreateFileLogger(PluginConfiguration configuration)
    {
        var logFileName = Path.Combine(Helpers.GetFilesFolder(), "cpdlc_log.txt");

        return new LoggerConfiguration()
            .WriteTo.File(
                path: logFileName,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: configuration.MaxLogFileAgeDays,
                outputTemplate: "{Timestamp:u} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .MinimumLevel.Is(configuration.LogLevel)
            .CreateLogger();
    }

    // The CPDLC logs go to the log file, and to the Extension Manager. The Microsoft logs do not go to the sink, so
    // the logs do not go round in a loop.
    ILogger ConfigureLogger(PluginConfiguration configuration, ILogger fileLogger)
    {
        return new LoggerConfiguration()
            .WriteTo.Logger(fileLogger)
            .WriteTo.Sink(_logSink)
            .MinimumLevel.Is(configuration.LogLevel)
            .CreateLogger();
    }

    // vatSys has no method that removes a custom menu item
    void AddMenuItem(CustomToolStripMenuItem menuItem)
    {
        MMI.AddCustomMenuItem(menuItem);

        var item = menuItem.Item;
        _stopActions.Push(() => item.Owner?.Items.Remove(item));
    }

    void EnsureDpiAwareness()
    {
        try
        {
            DpiAwareness.EnsureDpiAwareness();
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Cannot set the DPI awareness of vatSys: {ex.Message}");
        }
    }

    // Handles the messages from other plugins. See CpdlcMessages.
    void StartPluginMessenger()
    {
        try
        {
            var messenger = ServiceProvider.GetRequiredService<IPluginMessenger>();
            var mediator = ServiceProvider.GetRequiredService<IMediator>();
            var handlers = messenger.SubscribeHandlers(typeof(Extension).Assembly, mediator, new JsonMessageSerializer());
            _stopActions.Push(handlers.Dispose);
            messenger.Start();
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Cannot receive the messages from other plugins: {ex.Message}");
        }
    }

    void ApplyAdscTrackPatches()
    {
        try
        {
            AdscTrackPatches.Apply(ServiceProvider.GetRequiredService<AdscTrackDisplay>());
            _stopActions.Push(AdscTrackPatches.Remove);
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Cannot show ADS-C tracks on the ASD: {ex.Message}");
        }
    }

    void ApplyFakeAdscReportPatch()
    {
        try
        {
            FakeAdscReportPatch.Apply(SendFakeAdscReport, _errorWindow);
            _stopActions.Push(FakeAdscReportPatch.Remove);
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Cannot use fake ADS-C reports: {ex.Message}");
        }
    }

    void ApplyStripItemClickPatch()
    {
        try
        {
            StripItemClickPatch.Apply(_errorWindow);
            _stopActions.Push(StripItemClickPatch.Remove);
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Cannot handle clicks on the CPDLC strip items: {ex.Message}");
        }
    }

    // Runs on the UI thread when the ASD is clicked
    void SendFakeAdscReport(Coordinate position)
    {
        var fdr = MMI.SelectedTrack?.GetFDR();
        if (fdr is null)
            throw new InvalidOperationException("Select a track with a flight plan before you send a fake ADS-C report");

        if (fdr.PRL == -1)
            throw new InvalidOperationException($"{fdr.Callsign} has no reported level");

        var now = DateTimeOffset.UtcNow;
        var report = new CPDLCServer.Contracts.AdscReportDto(
            fdr.Callsign,
            ConnectionManager?.StationIdentifier ?? string.Empty,
            now,
            position.Latitude,
            position.Longitude,
            fdr.PRL,
            now,
            CPDLCServer.Contracts.AdscReportSource.Hoppie);

        Log.Information("Sending fake ADS-C report for {Callsign} at {Latitude} {Longitude} {Altitude}",
            report.Callsign,
            report.Latitude,
            report.Longitude,
            report.Altitude);

        _workQueue.Enqueue(async cancellationToken =>
        {
            var mediator = ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Publish(new AdscReportReceivedNotification(report), cancellationToken);
        });
    }

    void NetworkConnected(object sender, EventArgs e)
    {
        Log.Information("Connected to VATSIM as {Callsign}", Network.Callsign);
        _workQueue.Enqueue(_ =>
        {
            StartNdaRecalculationWorker();
            return Task.CompletedTask;
        });

        if (_configuration is { AutoConnect: true })
        {
            var configuration = _configuration;
            _workQueue.Enqueue(async cancellationToken =>
            {
                Log.Information("Connecting to the CPDLC server automatically");
                var mediator = ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new ConnectRequest(configuration.ServerEndpoint, configuration.Stations.First()), cancellationToken);
            });
        }
    }

    void NetworkDisconnected(object sender, EventArgs e)
    {
        Log.Information("Disconnected from VATSIM");

        try
        {
            _workQueue.Enqueue(_ => StopNdaRecalculationWorker());

            _workQueue.Enqueue(async cancellationToken =>
            {
                var mediator =  ServiceProvider.GetService<IMediator>();
                if (mediator is null)
                    return;

                await mediator.Send(new DisconnectRequest(), cancellationToken).ConfigureAwait(false);
            });
        }
        catch (Exception ex)
        {
            _errorWindow.Show(ex.Message);
        }
    }

    void StartNdaRecalculationWorker()
    {
        var interval = TimeSpan.FromMinutes(_configuration?.NdaRecalculationIntervalMinutes ?? 1);
        Log.Information("Starting NDA recalculation worker (interval: {Interval})", interval);
        _ndaRecalculationWorker = new BackgroundTask(async cancellationToken =>
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(interval, cancellationToken);
                    await RecalculateNextDataAuthorityForAllAircraft();
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    Log.Verbose("NDA recalculation worker cancellation requested");
                }
                catch (Exception ex)
                {
                    _errorWindow.Show(ex.Message);
                }
            }
        });
        _ndaRecalculationWorker.Start();
    }

    async Task StopNdaRecalculationWorker()
    {
        if (_ndaRecalculationWorker is null)
            return;

        Log.Information("Stopping NDA recalculation worker");
        await _ndaRecalculationWorker.DisposeAsync();
        _ndaRecalculationWorker = null;
    }

    async Task RecalculateNextDataAuthorityForAllAircraft()
    {
        var store = ServiceProvider.GetRequiredService<AircraftConnectionStore>();
        var connections = await store.All(CancellationToken.None);

        var ourAircraft = connections
            .Where(c => c.StationId == ConnectionManager?.StationIdentifier &&
                       c.DataAuthorityState == CPDLCServer.Contracts.DataAuthorityState.CurrentDataAuthority);

        foreach (var aircraft in ourAircraft)
        {
            var fdr = FDP2.GetFDRs.FirstOrDefault(f => f.Callsign == aircraft.Callsign);
            if (fdr is null || !fdr.IsTrackedByMe)
                continue;

            var mediator = ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new UpdateNextDataAuthorityRequest(fdr.Callsign, fdr.GetSectorEntries()));
        }
    }

    ColourCache CacheLabelColours()
    {
        // Need to cache these for thread-safe access

        var downlinkColor = VatSysColours.GetColour(Colours.Identities.CPDLCDownlink).Color;
        var customDownlinkColor = new CustomColour(downlinkColor.R, downlinkColor.G, downlinkColor.B);

        var unableColor = Theme.CPDLCUnableDownlinkColor.Color;
        var customUnableDownlinkColor = new CustomColour(unableColor.R, unableColor.G, unableColor.B);

        var suspendedColor = Theme.CPDLCSuspendedColor.Color;
        var customSuspendedColor = new CustomColour(suspendedColor.R, suspendedColor.G, suspendedColor.B);

        return new ColourCache
        {
            DownlinkBackgroundColour = customDownlinkColor,
            UnableBackgroundColour = customUnableDownlinkColor,
            SuspendedForegroundColour = customSuspendedColor
        };
    }

    void AddToolbarItems()
    {
        const string menuItemCategory = "CPDLC";

        var setupMenuItem = new CustomToolStripMenuItem(
            CustomToolStripMenuItemWindowType.Main,
            menuItemCategory,
            new ToolStripMenuItem("Setup"));
        setupMenuItem.Item.Click += (_, _) =>
        {
            _workQueue.Enqueue(async cancellationToken =>
            {
                var mediator = ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new OpenSetupWindowRequest(), cancellationToken);
            });
        };

        AddMenuItem(setupMenuItem);

        var currentMessagesMenuItem = new CustomToolStripMenuItem(
            CustomToolStripMenuItemWindowType.Main,
            menuItemCategory,
            new ToolStripMenuItem("Current Messages"));
        currentMessagesMenuItem.Item.Click += (_, _) =>
        {
            _workQueue.Enqueue(async cancellationToken =>
            {
                var mediator = ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new OpenCurrentMessagesWindowRequest(OpenedAutomatically: false), cancellationToken);
            });
        };

        AddMenuItem(currentMessagesMenuItem);

        var historyMenuItem = new CustomToolStripMenuItem(
            CustomToolStripMenuItemWindowType.Main,
            menuItemCategory,
            new ToolStripMenuItem("History"));
        historyMenuItem.Item.Click += (_, _) =>
        {
            _workQueue.Enqueue(async cancellationToken =>
            {
                var selectedCallsign = MMI.SelectedTrack?.GetFDR()?.Callsign;

                var mediator = ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new OpenHistoryWindowRequest(selectedCallsign), cancellationToken);
            });
        };

        AddMenuItem(historyMenuItem);

        var adsContractMenuItem = new CustomToolStripMenuItem(
            CustomToolStripMenuItemWindowType.Main,
            menuItemCategory,
            new ToolStripMenuItem("ADS Contract"));
        adsContractMenuItem.Item.Click += (_, _) =>
        {
            _workQueue.Enqueue(async cancellationToken =>
            {
                var selectedCallsign = MMI.SelectedTrack?.GetFDR()?.Callsign;

                var mediator = ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new OpenADSContractWindowRequest(selectedCallsign), cancellationToken);
            });
        };

        AddMenuItem(adsContractMenuItem);

#if DEBUG
        var editorMenuItem = new CustomToolStripMenuItem(
            CustomToolStripMenuItemWindowType.Main,
            menuItemCategory,
            new ToolStripMenuItem("CPDLC Editor"));
        editorMenuItem.Item.Click += (_, _) =>
        {
            _workQueue.Enqueue(async cancellationToken =>
            {
                var selectedCallsign = MMI.SelectedTrack?.GetFDR()?.Callsign;
                if (selectedCallsign is null)
                    throw new InvalidOperationException("Select a track with a flight plan before you open the CPDLC Editor");

                var mediator = ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new OpenEditorWindowRequest(selectedCallsign), cancellationToken);
            });
        };

        AddMenuItem(editorMenuItem);

        var fakeAdscReportMenuItem = new CustomToolStripMenuItem(
            CustomToolStripMenuItemWindowType.Main,
            menuItemCategory,
            new ToolStripMenuItem("Fake ADS-C Report"));
        fakeAdscReportMenuItem.Item.Click += (_, _) => FakeAdscReportPatch.Arm();

        AddMenuItem(fakeAdscReportMenuItem);
#endif

        if (_configuration?.ShowInstallationMenuItems ?? true)
        {
            var status = XmlInstaller.GetStatus();
            if (!string.IsNullOrEmpty(status.ErrorMessage))
                return;

            _labelsInstalled = status.IsInstalled;

            var toolStripItem = new ToolStripMenuItem(_labelsInstalled ? UninstallMenuLabel : InstallMenuLabel);
            toolStripItem.Click += (_, _) =>
            {
                if (_labelsInstalled)
                    RunUninstall();
                else
                    RunInstall();
            };

            _installationMenuItem = toolStripItem;

            var menuItem = new CustomToolStripMenuItem(
                CustomToolStripMenuItemWindowType.Main,
                menuItemCategory,
                toolStripItem);
            AddMenuItem(menuItem);
        }
    }

    void CheckXmlInstallation()
    {
        try
        {
            var status = XmlInstaller.GetStatus();
            if (!string.IsNullOrEmpty(status.ErrorMessage))
            {
                Log.Warning("Could not verify Labels.xml/Strips.xml installation: {Error}", status.ErrorMessage);
                return;
            }

            if (!status.IsInstalled)
            {
                _errorWindow.Show("CPDLC Label and Strip items must be installed. Please install them from the CPDLC menu.");
            }
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Failed to verify Labels.xml/Strips.xml installation: {ex.Message}");
        }
    }

    void RunInstall()
    {
        try
        {
            var result = XmlInstaller.Install();
            if (result.Succeeded)
            {
                SetInstallationMenuState(installed: true);
                var reloaded = TryReloadXml();
                System.Windows.Forms.MessageBox.Show(
                    reloaded
                        ? "CPDLC label & strip items installed successfully."
                        : "CPDLC label & strip items installed successfully.\n\nPlease restart vatSys to apply the changes.",
                    Name,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                System.Windows.Forms.MessageBox.Show(
                    $"Failed to install CPDLC label & strip items.\n\n{result.ErrorMessage}",
                    Name,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Failed to install label & strip items: {ex.Message}");
        }
    }

    void SetInstallationMenuState(bool installed)
    {
        _labelsInstalled = installed;
        if (_installationMenuItem is not null)
            _installationMenuItem.Text = installed ? UninstallMenuLabel : InstallMenuLabel;
    }

    void RunUninstall()
    {
        try
        {
            var result = XmlInstaller.Uninstall();
            if (result.Succeeded)
            {
                SetInstallationMenuState(installed: false);
                var reloaded = TryReloadXml();
                System.Windows.Forms.MessageBox.Show(
                    reloaded
                        ? "CPDLC label & strip items uninstalled successfully."
                        : "CPDLC label & strip items uninstalled successfully.\n\nPlease restart vatSys to apply the changes.",
                    Name,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            else
            {
                System.Windows.Forms.MessageBox.Show(
                    $"Failed to uninstall CPDLC label & strip items.\n\n{result.ErrorMessage}",
                    Name,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Failed to uninstall label & strip items: {ex.Message}");
        }
    }

    bool TryReloadXml()
    {
        try
        {
            XmlReloader.Reload();
            return true;
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Failed to reload Labels.xml/Strips.xml: {ex.Message}");
            return false;
        }
    }

    public void OnFDRUpdate(FDP2.FDR updated)
    {
        try
        {
            // Record the last known owner of each FDR
            _workQueue.Enqueue(async cancellationToken =>
            {
                Log.Verbose(
                    "{Callsign}: IsTracked {IsTracked}; IsTrackedByMe: {IsTrackedByMe}; Controller Tracking: {CurrentController}; Handoff Controller: {HandoffController}",
                    updated.Callsign,
                    updated.IsTracked,
                    updated.IsTrackedByMe,
                    updated.ControllerTracking?.Callsign,
                    updated.HandoffController?.Callsign);

                var jurisdictionChecker = ServiceProvider.GetRequiredService<IJurisdictionChecker>();

                var previousRecord = jurisdictionChecker.GetOwnershipRecord(updated.Callsign);
                jurisdictionChecker.RecordFdrOwner(updated.Callsign, updated.ControllerTracking?.Callsign);

                var record = jurisdictionChecker.GetOwnershipRecord(updated.Callsign);

                // Tell the Current Messages Window that the dialogues it must show can be different
                if (previousRecord?.CurrentOwner != record?.CurrentOwner)
                    WeakReferenceMessenger.Default.Send(new FdrOwnerChanged(updated.Callsign));

                if (record?.PreviousOwner != Network.Callsign)
                    return;

                // We were the previous owner, process the handoff
                Log.Information("{Callsign} handoff to {NextController}", updated.Callsign, record.CurrentOwner);
                var mediator = ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Publish(new HandoffCompletedNotification(updated.Callsign, record.CurrentOwner), cancellationToken);
            });

            // Ensure the next data authority is up-to-date
            _workQueue.Enqueue(async cancellationToken =>
            {
                var handoffMediator = ServiceProvider.GetRequiredService<IMediator>();
                await handoffMediator.Send(new UpdateNextDataAuthorityRequest(updated.Callsign, updated.GetSectorEntries()), cancellationToken);
            });

            // Re-build the CPDLC status label items
            QueueLabelRebuild();

            // If this flight has any dialogues that we have jurisdiction over, open the current messages window
            // Ensures flights handed off to us open the window so we can see their requests
            // A closed dialogue stays in the window until it is archived (e.g. a downlink that needs no response)
            _workQueue.Enqueue(async cancellationToken =>
            {
                var store = ServiceProvider.GetRequiredService<DialogueStore>();
                var jurisdictionChecker = ServiceProvider.GetRequiredService<IJurisdictionChecker>();

                var hasDialoguesToDisplay = (await store.All(cancellationToken))
                    .Where(d => d.AircraftCallsign == updated.Callsign)
                    .Any(d => !d.IsArchived && jurisdictionChecker.ShouldDisplayDialogue(d));

                // vatSys updates the FDRs often. If the window is open, do not post to the UI thread to open it again.
                var windowManager = ServiceProvider.GetRequiredService<WindowManager>();
                if (hasDialoguesToDisplay && !windowManager.IsOpen(WindowKeys.CurrentMessages))
                {
                    var mediator = ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new OpenCurrentMessagesWindowRequest(OpenedAutomatically: true), cancellationToken);
                }
            });
        }
        catch (Exception ex)
        {
            _errorWindow.Show(ex.Message);
        }
    }

    public CustomLabelItem? GetCustomLabelItem(
        string itemType,
        Track track,
        FDP2.FDR flightDataRecord,
        RDP.RadarTrack radarTrack)
    {
        try
        {
            if (itemType.StartsWith("CPDLCPLUGIN_TEXTSTATUS"))
                return _textStatusProvider.GetLabelItem(itemType, flightDataRecord);

            if (itemType.StartsWith("CPDLCPLUGIN_CPDLCSTATUS"))
                return _cpdlcStatusProvider.GetLabelItem(itemType, flightDataRecord);
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Failed to generate custom label item: {ex.Message}");
        }

        return null;
    }

    public CustomStripItem? GetCustomStripItem(
        string itemType,
        Track track,
        FDP2.FDR flightDataRecord,
        RDP.RadarTrack radarTrack)
    {
        try
        {
            if (itemType.StartsWith("CPDLCPLUGIN_TEXTSTATUS"))
                return _textStatusProvider.GetStripItem(itemType, flightDataRecord);

            if (itemType.StartsWith("CPDLCPLUGIN_CPDLCSTATUS"))
                return _cpdlcStatusProvider.GetStripItem(itemType, flightDataRecord);
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Failed to generate custom strip item: {ex.Message}");
        }

        return null;
    }

    public CustomColour? SelectASDTrackColour(Track track) => null;

    public CustomColour? SelectGroundTrackColour(Track track) => null;

    // vatSys updates the FDRs often, and each rebuild reads all the FDRs. A rebuild reads the state when it runs. So
    // if a rebuild is already in the work queue, do not queue another one.
    void QueueLabelRebuild()
    {
        if (Interlocked.Exchange(ref _isLabelRebuildQueued, 1) == 1)
            return;

        _workQueue.Enqueue(cancellationToken =>
        {
            // Clear the flag before the rebuild reads the state. Then a change during the rebuild queues a new rebuild.
            Interlocked.Exchange(ref _isLabelRebuildQueued, 0);
            return RebuildCpdlcStatusLabelItems(cancellationToken);
        });
    }

    async Task RebuildCpdlcStatusLabelItems(CancellationToken cancellationToken = default)
    {
        try
        {
            var mediator =  ServiceProvider.GetRequiredService<IMediator>();
            await mediator.Send(new RebuildCpdlcStatusLabelItemsRequest(), cancellationToken);
        }
        catch (Exception ex)
        {
            _errorWindow.Show(ex.Message);
        }
    }

    public void Receive(ConnectedAircraftChanged _)
    {
        try
        {
            QueueLabelRebuild();
        }
        catch (Exception ex)
        {
            _errorWindow.Show(ex.Message);
        }
    }

    public void Receive(DialogueChangedNotification dialogueChangedNotification)
    {
        try
        {
            // The rebuild is in the work queue before the next work item. So the labels are rebuilt before the window
            // opens.
            QueueLabelRebuild();

            _workQueue.Enqueue(async cancellationToken =>
            {
                // Try to open the Current Messages Window if this dialogue is relevant to the controller
                var jurisdictionChecker = ServiceProvider.GetRequiredService<IJurisdictionChecker>();
                if (dialogueChangedNotification.Dialogue.IsArchived ||
                    !jurisdictionChecker.ShouldDisplayDialogue(dialogueChangedNotification.Dialogue))
                {
                    return;
                }

                // If the window is open, do not post to the UI thread to open and activate it again
                var windowManager = ServiceProvider.GetRequiredService<WindowManager>();
                if (windowManager.IsOpen(WindowKeys.CurrentMessages))
                    return;

                var mediator = ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new OpenCurrentMessagesWindowRequest(OpenedAutomatically: true), cancellationToken);
            });
        }
        catch (Exception ex)
        {
            _errorWindow.Show(ex.Message);
        }
    }
}
