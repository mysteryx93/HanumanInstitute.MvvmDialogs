using System.Windows.Input;
using Microsoft.UI.Xaml.Controls;

namespace MvvmDialogs.Samples;

/// <summary>
/// Runs a command when the close button of a TabViewItem is clicked, since TabViewItem offers only an event.
/// </summary>
public static class TabClose
{
    /// <summary>
    /// Identifies the command that closes the tab's item.
    /// </summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command",
        typeof(ICommand),
        typeof(TabClose),
        new PropertyMetadata(null, OnCommandChanged));

    /// <summary>
    /// Gets the command that closes the tab's item.
    /// </summary>
    /// <param name="item">The tab.</param>
    /// <returns>The command, or null.</returns>
    public static ICommand? GetCommand(TabViewItem item) => (ICommand?)item.GetValue(CommandProperty);

    /// <summary>
    /// Sets the command that closes the tab's item.
    /// </summary>
    /// <param name="item">The tab.</param>
    /// <param name="value">The command, or null.</param>
    public static void SetCommand(TabViewItem item, ICommand? value) => item.SetValue(CommandProperty, value);

    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TabViewItem item)
        {
            return;
        }
        item.CloseRequested -= OnCloseRequested;
        if (e.NewValue != null)
        {
            item.CloseRequested += OnCloseRequested;
        }
    }

    private static void OnCloseRequested(TabViewItem sender, TabViewTabCloseRequestedEventArgs args)
    {
        if (GetCommand(sender) is { } command && command.CanExecute(null))
        {
            command.Execute(null);
        }
    }
}
