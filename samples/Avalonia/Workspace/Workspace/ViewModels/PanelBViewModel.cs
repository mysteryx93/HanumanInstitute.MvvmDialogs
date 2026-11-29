namespace MvvmDialogs.Samples.Workspace.ViewModels;

/// <summary>
/// Asks for confirmation when closing panel B.
/// </summary>
/// <param name="dialogs">Prompts before closing the panel.</param>
public partial class PanelBViewModel(IDialogService dialogs) : PanelViewModel, IActivable, IViewClosing
{
    public MainViewModel? Owner { get; set; }

    [Reactive]
    public partial bool AskForConfirmation { get; set; }

    /// <inheritdoc />
    public event EventHandler? RequestActivate;

    public void OnClosing(CancelEventArgs e) => e.Cancel = AskForConfirmation;

    public async Task OnClosingAsync(CancelEventArgs e)
    {
        RequestActivate?.Invoke(this, EventArgs.Empty);
        e.Cancel = await dialogs.ShowMessageBoxAsync(
            Owner,
            $"Close {Title}?",
            "Confirm close",
            MessageBoxButton.YesNo,
            defaultResult: false) != true;
    }
}
