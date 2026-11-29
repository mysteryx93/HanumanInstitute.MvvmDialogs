using MvvmDialogs.Samples.Workspace.ViewModels;

namespace MauiWorkspace.Views;

/// <summary>
/// Displays the tool view for the panel in its binding context.
/// </summary>
public partial class ToolPaneView : ContentView
{
    /// <summary>
    /// Loads the available panel templates.
    /// </summary>
    public ToolPaneView() => InitializeComponent();

    // Signals a tap on the clock or interaction with the confirmation option.
    internal event EventHandler? Interacted;

        protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        var key = BindingContext switch
        {
            PanelAViewModel => "Clock",
            PanelBViewModel => "Confirmation",
            _ => null
        };
        Content = key == null ? null : (View)((DataTemplate)Resources[key]).CreateContent();
    }

    // Activate the clock panel when its content is tapped.
    private void OnClockTapped(object? sender, TappedEventArgs args) => Interacted?.Invoke(this, EventArgs.Empty);

    // Raise the panel when the confirmation option receives focus.
    private void OnConfirmationFocused(object? sender, FocusEventArgs args) => Interacted?.Invoke(this, EventArgs.Empty);

    // Give the caption the same action as the checkbox.
    private void OnConfirmationTapped(object? sender, TappedEventArgs args)
    {
        if (BindingContext is PanelBViewModel panel)
        {
            panel.AskForConfirmation = !panel.AskForConfirmation;
            Interacted?.Invoke(this, EventArgs.Empty);
        }
    }
}
