using CPDLCPlugin.LabelItems;
using CPDLCPlugin.Extensions;
using CPDLCServer.Contracts;
using MediatR;
using Serilog;
using vatsys;
using vatsys.Plugin;
using VatSysExtensions.Core;

namespace CPDLCPlugin.Messages;

public record RebuildCpdlcStatusLabelItemsRequest : IRequest;

public class RebuildCpdlcStatusLabelItemsRequestHandler(
    CpdlcStatusLabelItemProvider cpdlcStatusProvider,
    ColourCache colourCache,
    DialogueStore dialogueStore,
    AircraftConnectionStore aircraftConnectionStore,
    AcarsStationStore acarsStationStore,
    SuspendedMessageStore suspendedMessageStore,
    IJurisdictionChecker jurisdictionChecker,
    IMediator mediator,
    IErrorWindow errorWindow,
    ILogger logger,
    Extension plugin) : IRequestHandler<RebuildCpdlcStatusLabelItemsRequest>
{
    public async Task Handle(RebuildCpdlcStatusLabelItemsRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var newLabelItems = new Dictionary<string, CustomLabelItem>();

            var connectedAircraft = await aircraftConnectionStore.All(cancellationToken);

            if (plugin.ConnectionManager is null || !plugin.ConnectionManager.IsConnected)
            {
                cpdlcStatusProvider.Clear();
                return;
            }

            foreach (var flightDataRecord in FDP2.GetFDRs)
            {
                if (cancellationToken.IsCancellationRequested)
                    return;

                if (flightDataRecord is null)
                    continue;

                try
                {
                    var callsign = flightDataRecord.Callsign;
                    if (string.IsNullOrEmpty(callsign))
                        continue;

                    var connection = connectedAircraft.FirstOrDefault(c => c.Callsign == callsign && c.StationId == plugin.ConnectionManager.StationIdentifier);

                    var openDialogues = (await dialogueStore.All(cancellationToken))
                        .Where(d => d.AircraftCallsign == callsign && (!d.IsClosed || !d.IsArchived))
                        .ToArray();

                    if (cancellationToken.IsCancellationRequested)
                        return;

                    var openDownlinkMessages = openDialogues
                        .SelectMany(d => d.Messages ?? [])
                        .OfType<DownlinkMessageDto>()
                        .Where(m => !m.IsClosed || !m.IsAcknowledged)
                        .ToArray();

                    var hasOpenDownlinkMessages = openDownlinkMessages.Any();

                    var isOnAcarsNetwork = await acarsStationStore.IsOnline(callsign, cancellationToken);

                    var unacknowledgedUnableReceived = openDialogues
                        .SelectMany(d => d.Messages ?? [])
                        .OfType<DownlinkMessageDto>()
                        .Any(m => m.HasElement(DownlinkElementIds.Unable) && !m.IsAcknowledged);

                    var hasSuspendedMessage = suspendedMessageStore.HasSuspendedMessage(callsign);

                    var text = " ";
                    CustomColour? backgroundColour = null;
                    CustomColour? foregroundColour = null;
                    Action<CustomLabelItemMouseClickEventArgs>? onMouseClick = null;

                    if (isOnAcarsNetwork && connection is null)
                    {
                        text = ".";
                        onMouseClick = args =>
                        {
                            try
                            {
                                if (args.Button != CustomLabelItemMouseButton.Left)
                                    return;

                                mediator.Send(new OpenConnectionRequestWindowRequest(callsign));
                                args.Handled = true;
                            }
                            catch (Exception ex)
                            {
                                errorWindow.Show($"Error opening CPDLC connection request window: {ex.Message}");
                            }
                        };
                    }
                    else if (connection is not null && connection.DataAuthorityState == DataAuthorityState.NextDataAuthority)
                    {
                        text = "-";
                        onMouseClick = args =>
                        {
                            try
                            {
                                if (args.Button != CustomLabelItemMouseButton.Left)
                                    return;

                                mediator.Send(new OpenEditorWindowRequest(callsign));
                                args.Handled = true;
                            }
                            catch (Exception ex)
                            {
                                errorWindow.Show($"Error opening CPDLC Window: {ex.Message}");
                            }
                        };
                    }
                    else if (connection is not null && connection.DataAuthorityState == DataAuthorityState.CurrentDataAuthority)
                    {
                        text = "+";
                        onMouseClick = args =>
                        {
                            try
                            {
                                if (args.Button != CustomLabelItemMouseButton.Left)
                                    return;

                                mediator.Send(new OpenEditorWindowRequest(callsign));
                                args.Handled = true;
                            }
                            catch (Exception ex)
                            {
                                errorWindow.Show($"Error opening CPDLC window: {ex.Message}");
                            }
                        };

                        // Color only changes if it's relevent to us
                        if (openDialogues.Any(jurisdictionChecker.ShouldDisplayDialogue))
                        {
                            if (unacknowledgedUnableReceived)
                            {
                                logger.Debug("[{Callsign}] Setting UNABLE background (light green) - unacknowledged UNABLE received", callsign);
                                backgroundColour = colourCache.UnableBackgroundColour;
                            }
                            else if (hasOpenDownlinkMessages)
                            {
                                logger.Debug("[{Callsign}] Setting downlink background (green) - {Count} open downlink(s): {@Messages}",
                                    callsign,
                                    openDownlinkMessages.Length,
                                    openDownlinkMessages.Select(m => new { m.MessageId, m.Elements, m.IsClosed, m.IsAcknowledged, Closed = m.Closed, Acknowledged = m.Acknowledged }));
                                backgroundColour = colourCache.DownlinkBackgroundColour;
                            }
                            else
                            {
                                logger.Debug("[{Callsign}] No background - no open downlink messages", callsign);
                            }
                        }
                        else
                        {
                            logger.Debug("[{Callsign}] No background - no dialogues in jurisdiction", callsign);
                        }

                        if (hasSuspendedMessage)
                        {
                            foregroundColour = colourCache.SuspendedForegroundColour;
                        }
                    }

                    var labelItem = new CustomLabelItem
                    {
                        Type = "CPDLCPLUGIN_CPDLCSTATUS",
                        Text = text
                    };

                    if (backgroundColour is not null)
                    {
                        labelItem.BackColourIdentity = Colours.Identities.Custom;
                        labelItem.CustomBackColour = backgroundColour;
                    }

                    if (foregroundColour is not null)
                    {
                        labelItem.ForeColourIdentity = Colours.Identities.Custom;
                        labelItem.CustomForeColour = foregroundColour;
                    }

                    if (onMouseClick is not null)
                    {
                        labelItem.OnMouseClick = onMouseClick;
                    }

                    newLabelItems[callsign] = labelItem;
                }
                catch (Exception ex)
                {
                    // Log but continue processing other aircraft
                    errorWindow.Show($"Error processing label for {flightDataRecord.Callsign ?? "unknown"}: {ex.Message}");
                }
            }

            cpdlcStatusProvider.Replace(newLabelItems);
        }
        catch (Exception ex)
        {
            errorWindow.Show(ex.Message);
        }
    }
}
