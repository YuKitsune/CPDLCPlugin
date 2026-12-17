using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Messaging;
using CPDLC.Messages;
using CPDLCPlugin.Messages;
using CPDLCPlugin.Popups;
using CPDLCPlugin.ViewModels;
using VatSysExtensions.Windows;

namespace CPDLCPlugin.Windows;

public partial class EditorView : UserControl, IRecipient<DisconnectedNotification>
{
    readonly IWindowHandle _windowHandle;

    // The button that opened the parameter popup that closed last.
    // It is null after the mouse input that closed the popup is complete.
    UIElement? _closedPopupTarget;

    public EditorView(EditorViewModel viewModel, IWindowHandle windowHandle)
    {
        InitializeComponent();
        DataContext = viewModel;
        _windowHandle = windowHandle;

        WeakReferenceMessenger.Default.Register(this);
        _windowHandle.BeforeClose += (_, _) => OnClosing();
    }

    public void Receive(DisconnectedNotification message)
    {
        _windowHandle.Close();
    }

    // The window disposes the view model when it closes
    void OnClosing()
    {
        WeakReferenceMessenger.Default.Unregister<DisconnectedNotification>(this);
    }

    void MessageClassElement_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element ||
            element.DataContext is not UplinkMessageTemplateViewModel template ||
            DataContext is not EditorViewModel viewModel)
            return;

        viewModel.AddMessageElementCommand.Execute(template);
        e.Handled = true;
    }

    void LineNumberButton_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element ||
            element.DataContext is not UplinkMessageElementViewModel messageElement ||
            DataContext is not EditorViewModel viewModel)
            return;

        switch (e.ChangedButton)
        {
            case MouseButton.Left:
                viewModel.ToggleMessageElementSelectionCommand.Execute(messageElement);
                break;

            case MouseButton.Right:
                viewModel.InsertMessageElementAboveCommand.Execute(messageElement);
                break;

            case MouseButton.Middle:
                viewModel.ClearMessageElementCommand.Execute(messageElement);
                break;
        }

        // Don't mark as handled so button gets visual feedback
    }

    // Left click: Show the popup for the type, or start editing if the type has no popup.
    // The popup opens when the mouse button is released. A popup that opens when the button is pressed closes when
    // the button is released, because the popup loses the mouse capture.
    void TemplatePartButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: UplinkMessageTemplateElementComponentViewModel templatePart } element)
            return;

        if (!TryOpenPopup(templatePart, element))
            templatePart.IsEditing = true;
    }

    void TemplatePartButton_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement element ||
            element.DataContext is not UplinkMessageTemplateElementComponentViewModel templatePart)
            return;

        switch (e.ChangedButton)
        {
            // Left click on the button that opened the popup: Close the popup, and do not open it again.
            // The popup can close before the button gets the click, so also look at the popup that closed last.
            // A handled mouse down does not press the button, so there is no Click event.
            case MouseButton.Left:
                foreach (var popup in new[] { FixedValuesPopupHost, LevelPopupHost, SpeedPopupHost })
                {
                    if (popup.IsOpen && popup.PlacementTarget == element)
                    {
                        popup.IsOpen = false;
                        e.Handled = true;
                    }
                }

                if (_closedPopupTarget == element)
                    e.Handled = true;
                break;

            // Middle click: Clear the value
            case MouseButton.Middle:
                templatePart.Value = null;
                e.Handled = true;
                break;

            // Right-click for manual text entry, if the type accepts it
            case MouseButton.Right:
                if (templatePart.AllowsManualEntry)
                    templatePart.IsEditing = true;
                break;
        }
    }

    // Returns false if the type has no popup
    bool TryOpenPopup(UplinkMessageTemplateElementComponentViewModel templatePart, UIElement placementTarget)
    {
        if (DataContext is not EditorViewModel viewModel)
            return false;

        switch (templatePart.ParameterType)
        {
            case ParameterType.Altitude:
                LevelPopup.DataContext = viewModel.CreateLevelPopupViewModel(templatePart, () => LevelPopupHost.IsOpen = false);
                OpenPopup(LevelPopupHost, placementTarget);
                return true;

            case ParameterType.Time:
                var screenPoint = placementTarget.PointToScreen(new Point(0, placementTarget.RenderSize.Height));
                if (VatSysTimeMenu.TryShow(templatePart.Value, new System.Drawing.Point((int)screenPoint.X, (int)screenPoint.Y), out var time))
                    templatePart.Value = time;
                return true;

            case ParameterType.Speed:
                SpeedPopup.DataContext = viewModel.CreateSpeedPopupViewModel(templatePart, () => SpeedPopupHost.IsOpen = false);
                OpenPopup(SpeedPopupHost, placementTarget);
                return true;

            case ParameterType.Position or ParameterType.ToFrom or ParameterType.Direction or ParameterType.IcaoUnitName:
                FixedValuesPopup.DataContext = new FixedValuesPopupViewModel(templatePart, () => FixedValuesPopupHost.IsOpen = false);
                OpenPopup(FixedValuesPopupHost, placementTarget);
                return true;

            default:
                return false;
        }
    }

    static void OpenPopup(Popup popup, UIElement placementTarget)
    {
        popup.PlacementTarget = placementTarget;
        popup.IsOpen = true;
    }

    // Middle click: Close the popup
    void ParameterPopup_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle || sender is not Popup popup)
            return;

        popup.IsOpen = false;
        e.Handled = true;
    }

    // A click outside the popup closes the popup, and then the clicked element gets the same click.
    // Keep the button that opened the popup until the input is complete. Then a click on that button closes the popup,
    // and does not open it again. The Background priority is lower than the input priority, so the input is complete
    // before the dispatcher clears the button.
    void ParameterPopup_Closed(object? sender, EventArgs e)
    {
        if (sender is not Popup popup)
            return;

        _closedPopupTarget = popup.PlacementTarget;
        Dispatcher.BeginInvoke(new Action(() => _closedPopupTarget = null), DispatcherPriority.Background);
    }

    // Middle click on the text box: Cancel the manual entry, and restore the value.
    // This handler is on the parent of the text box. The event tunnels, so this handler runs before the CursorCapture
    // handler of the text box. That handler removes the focus, and the focus change submits the value.
    void TemplatePart_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle ||
            sender is not FrameworkElement { DataContext: UplinkMessageTemplateElementComponentViewModel templatePart } ||
            !templatePart.IsEditing ||
            DataContext is not EditorViewModel viewModel)
            return;

        viewModel.CancelEditingTemplatePartCommand.Execute(templatePart);
        e.Handled = true;

        // The CursorCapture handler does not run, so remove the focus here. Then CursorCapture releases the cursor.
        Keyboard.ClearFocus();
    }

    void TemplatePartTextBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not TextBox textBox)
            return;

        // Only focus when becoming visible
        if (e.NewValue is true)
        {
            textBox.Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    textBox.Focus();
                    Keyboard.Focus(textBox);
                    textBox.SelectAll();
                }),
                System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    void TemplatePartTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: UplinkMessageTemplateElementComponentViewModel templatePart } ||
            DataContext is not EditorViewModel viewModel)
            return;

        switch (e.Key)
        {
            // Enter: Save and exit editing
            case Key.Enter:
                viewModel.EndEditingTemplatePartCommand.Execute(templatePart);
                e.Handled = true;
                break;
            // Escape: Cancel editing (revert to original value would require storing it)
            case Key.Escape:
                viewModel.EndEditingTemplatePartCommand.Execute(templatePart);
                e.Handled = true;
                break;
        }
    }

    // Stops the characters that the parameter type does not accept
    void TemplatePartTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: UplinkMessageTemplateElementComponentViewModel templatePart })
            return;

        if (!e.Text.All(c => ParameterInputRules.IsAllowedCharacter(templatePart.ParameterType, c)))
            e.Handled = true;
    }

    // Stops pasted text that has characters that the parameter type does not accept
    void TemplatePartTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: UplinkMessageTemplateElementComponentViewModel templatePart })
            return;

        if (e.DataObject.GetData(typeof(string)) is not string text ||
            !text.All(c => ParameterInputRules.IsAllowedCharacter(templatePart.ParameterType, c)))
            e.CancelCommand();
    }

    // Right-click starts the manual text entry, and the text box opens below the mouse cursor.
    // Do not show the context menu of the text box when the controller releases the mouse button.
    void TemplatePartTextBox_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
    }

    // Use the keyboard focus, and not the logical focus. A middle-click releases the cursor and clears only the
    // keyboard focus (see CursorCapture), and the text box keeps the logical focus.
    void TemplatePartTextBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: UplinkMessageTemplateElementComponentViewModel templatePart } ||
            DataContext is not EditorViewModel viewModel)
            return;

        viewModel.EndEditingTemplatePartCommand.Execute(templatePart);
    }

    void DownlinkMessage_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: DownlinkMessageViewModel clickedMessage } ||
            DataContext is not EditorViewModel viewModel)
            return;

        // Toggle selection: if clicking on the already selected message, deselect it
        viewModel.SelectedDownlinkMessage = viewModel.SelectedDownlinkMessage == clickedMessage
            ? null
            : clickedMessage;

        e.Handled = true;
    }

    void DownlinkMessage_RightClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: DownlinkMessageViewModel downlinkMessage } element ||
            DataContext is not EditorViewModel viewModel)
            return;

        ExtendedDownlinkMessagePopup.PlacementTarget = element;
        viewModel.CurrentlyExtendedDownlinkMessage = downlinkMessage;
        ExtendedDownlinkMessagePopup.IsOpen = true;

        e.Handled = true;
    }

    void ExtendedDownlinkMessagePopup_MouseDown(object sender, MouseButtonEventArgs e)
    {
        // Close the popup on any click (left or right)
        ExtendedDownlinkMessagePopup.IsOpen = false;
        e.Handled = true;
    }

    void ExtendedDownlinkMessagePopup_Closed(object? sender, EventArgs e)
    {
        // Clear the extended message in the ViewModel when the popup closes
        if (DataContext is not EditorViewModel viewModel)
            return;

        viewModel.CurrentlyExtendedDownlinkMessage = null;
    }
}
