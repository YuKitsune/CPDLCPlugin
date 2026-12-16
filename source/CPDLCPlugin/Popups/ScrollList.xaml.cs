using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CPDLCPlugin.ViewModels;
using VatSysExtensions.Controls;

namespace CPDLCPlugin.Popups;

// A list of options for a popup. It is always ItemCount items high, and it shows the default option in the middle.
public partial class ScrollList : UserControl
{
    public const double ItemHeight = 25;
    public const int ItemCount = 9;
    public const double ScrollBarWidth = 20;

    // vatSys has more space above and below the items than at the sides
    public static readonly Thickness ListPadding = new(1, 4, 1, 6);

    // The items are in a sunken bevel with padding, so the list is higher than the items
    public static readonly double ListHeight =
        ItemHeight * ItemCount +
        ListPadding.Top + ListPadding.Bottom +
        Bevel.BorderThickness.Top + Bevel.BorderThickness.Bottom;

    public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(
        nameof(Options),
        typeof(ScrollListOption[]),
        typeof(ScrollList),
        new PropertyMetadata(Array.Empty<ScrollListOption>(), (d, _) => ((ScrollList)d).ScrollToDefault()));

    public ScrollListOption[] Options
    {
        get => (ScrollListOption[])GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }

    public static readonly DependencyProperty SelectCommandProperty = DependencyProperty.Register(
        nameof(SelectCommand),
        typeof(ICommand),
        typeof(ScrollList));

    // Runs when the controller selects an option. The parameter is the ScrollListOption.
    public ICommand? SelectCommand
    {
        get => (ICommand?)GetValue(SelectCommandProperty);
        set => SetValue(SelectCommandProperty, value);
    }

    public ScrollList()
    {
        InitializeComponent();
    }

    // Puts the default option in the middle of the list. If there is no default option, shows the middle of the list.
    // The list scrolls by item, so the offset is a number of items.
    void ScrollToDefault()
    {
        // The items are made after the layout, so scroll after the layout is complete
        Dispatcher.InvokeAsync(() =>
        {
            if (List.Template.FindName("ListScrollViewer", List) is not ScrollViewer scrollViewer)
                return;

            var count = Options.Length;
            var defaultIndex = Array.FindIndex(Options, o => o.IsDefault);
            var middleIndex = defaultIndex >= 0 ? defaultIndex : count / 2;
            var firstIndex = Math.Max(0, Math.Min(middleIndex - ItemCount / 2, count - ItemCount));

            scrollViewer.ScrollToVerticalOffset(firstIndex);
        }, DispatcherPriority.Loaded);
    }

    // The scroll bar thumb can move to an offset between two items.
    // vatSys shows only full items, so move to the nearest item.
    void List_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.OriginalSource is not ScrollViewer scrollViewer)
            return;

        var offset = scrollViewer.VerticalOffset;
        var itemOffset = Math.Round(offset);
        if (itemOffset != offset)
            scrollViewer.ScrollToVerticalOffset(itemOffset);
    }
}
