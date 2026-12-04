using CommunityToolkit.Mvvm.ComponentModel;
using CPDLC.Messages;

namespace CPDLCPlugin.ViewModels;

public interface IUplinkMessageElementComponentViewModel;

public partial class UplinkMessageTextElementComponentViewModel : ObservableObject, IUplinkMessageElementComponentViewModel
{
    [ObservableProperty]
    string value = string.Empty;

    public UplinkMessageTextElementComponentViewModel(string value)
    {
        Value = value;
    }
}

public partial class UplinkMessageTemplateElementComponentViewModel : ObservableObject, IUplinkMessageElementComponentViewModel
{
    [ObservableProperty]
    string placeholder = string.Empty;

    [ObservableProperty]
    string? value;

    [ObservableProperty]
    bool isEditing;

    // The value before the manual entry started. Cancelling the manual entry restores it.
    string? _valueBeforeEditing;

    public ParameterType ParameterType { get; }

    public int MaxLength => ParameterInputRules.MaxLength(ParameterType);

    public bool AllowsManualEntry => ParameterInputRules.AllowsManualEntry(ParameterType);

    // The values in the popup menu. An empty list means that there is no popup menu.
    public string[] FixedValues { get; }

    public UplinkMessageTemplateElementComponentViewModel(string placeholder, ParameterType parameterType, string[] fixedValues)
    {
        Placeholder = placeholder;
        ParameterType = parameterType;
        FixedValues = fixedValues;
        Value = string.Empty;
        IsEditing = false;
    }

    partial void OnIsEditingChanged(bool value)
    {
        if (value)
            _valueBeforeEditing = Value;
    }

    // Stops the manual entry, and restores the value from before the manual entry
    public void CancelEditing()
    {
        Value = _valueBeforeEditing;
        IsEditing = false;
    }
}
