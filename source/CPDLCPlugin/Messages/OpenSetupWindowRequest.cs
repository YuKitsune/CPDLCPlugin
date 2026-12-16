using CPDLCPlugin.Configuration;
using CPDLCPlugin.Server;
using CPDLCPlugin.ViewModels;
using CPDLCPlugin.Windows;
using MediatR;
using VatSysExtensions.Core;
using VatSysExtensions.Windows;

namespace CPDLCPlugin.Messages;

public record OpenSetupWindowRequest : IRequest;

public class OpenSetupWindowRequestHandler(
    WindowManager windowManager,
    PluginConfiguration pluginConfiguration,
    IMediator mediator,
    Extension plugin,
    IErrorWindow errorWindow,
    AuthenticationStore authenticationStore,
    IGuiInvoker guiInvoker,
    WindowEvents windowEvents)
    : IRequestHandler<OpenSetupWindowRequest>
{
    public Task Handle(OpenSetupWindowRequest request, CancellationToken cancellationToken)
    {
        windowManager.OpenOrFocus(
            WindowKeys.Setup,
            "CPDLC Setup",
            windowHandle =>
            {
                windowEvents.Broadcast(windowHandle, CpdlcMessages.SetupWindowOpened, CpdlcMessages.SetupWindowClosed);

                // Create the view model with current configuration and connection state
                var isConnected = plugin.ConnectionManager?.IsConnected ?? false;
                var viewModel = new SetupViewModel(
                    mediator,
                    errorWindow,
                    windowHandle,
                    authenticationStore,
                    guiInvoker,
                    plugin.ConnectionManager?.ServerEndpoint ?? pluginConfiguration.ServerEndpoint,
                    pluginConfiguration.Stations,
                    isConnected ? plugin.ConnectionManager!.StationIdentifier : pluginConfiguration.Stations.First(),
                    isConnected);

                var control = new SetupView(viewModel);
                return control;
            });

        return Task.CompletedTask;
    }
}
