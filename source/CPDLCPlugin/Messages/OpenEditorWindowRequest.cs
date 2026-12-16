using CPDLCPlugin.Configuration;
using CPDLCPlugin.ViewModels;
using CPDLCPlugin.Windows;
using MediatR;
using Serilog;
using VatSysExtensions.Core;
using VatSysExtensions.Windows;

namespace CPDLCPlugin.Messages;

public record OpenEditorWindowRequest(string Callsign) : IRequest;

public class OpenEditorWindowRequestHandler(
    WindowManager windowManager,
    PluginConfiguration pluginConfiguration,
    IMediator mediator,
    DialogueStore dialogueStore,
    SuspendedMessageStore suspendedMessageStore,
    IFlightDataProvider flightDataProvider,
    IErrorWindow errorWindow,
    IGuiInvoker guiInvoker,
    ILogger logger)
    : IRequestHandler<OpenEditorWindowRequest>
{
    public Task Handle(OpenEditorWindowRequest request, CancellationToken cancellationToken)
    {
        // Close any existing editor window before opening a new one
        // Each editor is specific to a callsign, so we always want a fresh window
        windowManager.Close(WindowKeys.Editor);

        windowManager.OpenOrFocus(
            WindowKeys.Editor,
            request.Callsign,
            windowHandle =>
            {
                var viewModel = new EditorViewModel(
                    request.Callsign,
                    dialogueStore,
                    pluginConfiguration.UplinkMessages,
                    suspendedMessageStore,
                    flightDataProvider,
                    mediator,
                    errorWindow,
                    guiInvoker,
                    windowHandle,
                    logger);

                var control = new EditorView(viewModel, windowHandle);
                return control;
            });

        return Task.CompletedTask;
    }
}
