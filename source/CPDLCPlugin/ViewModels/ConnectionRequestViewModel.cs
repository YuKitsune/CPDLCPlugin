using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CPDLCPlugin.Messages;
using MediatR;
using VatSysExtensions.Core;
using VatSysExtensions.Windows;

namespace CPDLCPlugin.ViewModels;

public partial class ConnectionRequestViewModel : ObservableObject
{
    readonly IMediator _mediator;
    readonly IErrorWindow _errorWindow;
    readonly IWindowHandle _windowHandle;

    [ObservableProperty] string callsign;
    [ObservableProperty] string[] availableStationIdentifiers;
    [ObservableProperty] string selectedStationIdentifier;

    // Example data for the XAML designer. Do not use at runtime.
    public ConnectionRequestViewModel()
    {
        Callsign = "QFA123AB";
        AvailableStationIdentifiers = ["YBBB", "YMMM"];
        SelectedStationIdentifier = "YBBB";
    }

    public ConnectionRequestViewModel(
        IMediator mediator,
        IErrorWindow errorWindow,
        IWindowHandle windowHandle,
        string callsign,
        string[] availableStationIdentifiers,
        string selectedStationIdentifier)
    {
        _mediator = mediator;
        _errorWindow = errorWindow;
        _windowHandle = windowHandle;
        Callsign = callsign;
        AvailableStationIdentifiers = availableStationIdentifiers;
        SelectedStationIdentifier = selectedStationIdentifier;
    }

    [RelayCommand]
    async Task Confirm()
    {
        try
        {
            await _mediator.Send(new SendConnectionRequestRequest(Callsign, SelectedStationIdentifier));
            _windowHandle.Close();
        }
        catch (Exception e)
        {
            _errorWindow.Show(e.Message);
        }
    }

    [RelayCommand]
    void Cancel()
    {
        _windowHandle.Close();
    }
}
