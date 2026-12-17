using CPDLCPlugin.Messages;
using CPDLCServer.Contracts;
using MediatR;
using VatSysExtensions.Core;

namespace CPDLCPlugin.Server;

public class MediatorMessageHandler(IMediator mediator, IErrorWindow errorWindow) : IDownlinkHandlerDelegate
{
    int _isDisconnecting;

    public async Task DialogueChanged(DialogueDto dialogue, CancellationToken cancellationToken)
    {
        try
        {
            await mediator.Publish(new DialogueChangedNotification(dialogue), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }
        catch (Exception ex)
        {
            errorWindow.Show($"Failed to handle DialogueChanged notification: {ex.Message}");
        }
    }

    public async Task AircraftConnectionUpdated(AircraftConnectionDto aircraftConnectionDto, CancellationToken cancellationToken)
    {
        try
        {
            await mediator.Publish(new AircraftConnectionUpdatedNotification(aircraftConnectionDto), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }
        catch (Exception ex)
        {
            errorWindow.Show($"Failed to handle AircraftConnectionUpdated notification: {ex.Message}");
        }
    }

    public async Task AircraftConnectionRemoved(string callsign, string stationId, CancellationToken cancellationToken)
    {
        try
        {
            await mediator.Publish(new AircraftConnectionRemovedNotification(callsign, stationId), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }
        catch (Exception ex)
        {
            errorWindow.Show($"Failed to handle AircraftConnectionRemoved notification: {ex.Message}");
        }
    }

    public async Task AcarsStationsUpdated(string[] callsigns, CancellationToken cancellationToken)
    {
        try
        {
            await mediator.Publish(new AcarsStationsUpdatedNotification(callsigns), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }
        catch (Exception ex)
        {
            errorWindow.Show($"Failed to handle AcarsStationsUpdated notification: {ex.Message}");
        }
    }

    public async Task AdscContractUpdated(AdscContractDto adscContractDto, CancellationToken cancellationToken)
    {
        try
        {
            await mediator.Publish(new AdscContractUpdatedNotification(adscContractDto), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }
        catch (Exception ex)
        {
            errorWindow.Show($"Failed to handle AdscContractUpdated notification: {ex.Message}");
        }
    }

    public async Task AdscContractRemoved(string callsign, string stationId, CancellationToken cancellationToken)
    {
        try
        {
            await mediator.Publish(new AdscContractRemovedNotification(callsign, stationId), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }
        catch (Exception ex)
        {
            errorWindow.Show($"Failed to handle AdscContractRemoved notification: {ex.Message}");
        }
    }

    public async Task AdscReportReceived(AdscReportDto adscReportDto, CancellationToken cancellationToken)
    {
        try
        {
            await mediator.Publish(new AdscReportReceivedNotification(adscReportDto), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }
        catch (Exception ex)
        {
            errorWindow.Show($"Failed to handle AdscReportReceived notification: {ex.Message}");
        }
    }

    public async Task AdscReportExpired(string callsign, string stationId, CancellationToken cancellationToken)
    {
        try
        {
            await mediator.Publish(new AdscReportExpiredNotification(callsign, stationId), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Expected when cancellation is requested
        }
        catch (Exception ex)
        {
            errorWindow.Show($"Failed to handle AdscReportExpired notification: {ex.Message}");
        }
    }

    public void Error(Exception error)
    {
        errorWindow.Show($"Error from SignalR connection: {error.Message}");
        if (Interlocked.CompareExchange(ref _isDisconnecting, 1, 0) == 0)
        {
            _ = DisconnectAsync();
        }
    }

    async Task DisconnectAsync()
    {
        try
        {
            await mediator.Send(new DisconnectRequest());
        }
        catch (Exception ex)
        {
            errorWindow.Show($"Failed to disconnect after SignalR error: {ex.Message}");
        }
        finally
        {
            Interlocked.Exchange(ref _isDisconnecting, 0);
        }
    }
}
