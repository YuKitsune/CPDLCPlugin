using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CPDLCPlugin.ViewModels;

namespace CPDLCPlugin.Windows;

public partial class ADSContractView : UserControl
{
    readonly ADSContractViewModel _viewModel;

    public ADSContractView(ADSContractViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    void CallsignButton_Click(object sender, RoutedEventArgs e)
    {
        CallsignButton.Visibility = Visibility.Collapsed;
        CallsignTextBox.Visibility = Visibility.Visible;
        CallsignTextBox.Focus();
        CallsignTextBox.SelectAll();
    }

    void CallsignTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        _viewModel.LoadContractCommand.Execute(null);
        CallsignTextBox.Visibility = Visibility.Collapsed;
        CallsignButton.Visibility = Visibility.Visible;

        e.Handled = true;
    }

    void SelectedPeriodButton_Click(object sender, RoutedEventArgs e)
    {
        CustomPeriodInput.Text = string.Empty;
        PeriodPopup.IsOpen = true;
    }

    void PeriodButton_Click(object sender, RoutedEventArgs e)
    {
        PeriodPopup.IsOpen = false;
    }

    // The custom period has only the digits 0 to 9
    void CustomPeriodInput_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (!e.Text.All(IsDigit))
            e.Handled = true;
    }

    // Stops pasted text that has characters that are not digits
    void CustomPeriodInput_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetData(typeof(string)) is not string text || !text.All(IsDigit))
            e.CancelCommand();
    }

    static bool IsDigit(char c) => c is >= '0' and <= '9';

    void CustomPeriodInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        _viewModel.SelectCustomPeriodCommand.Execute(CustomPeriodInput.Text);
        PeriodPopup.IsOpen = false;

        e.Handled = true;
    }
}

