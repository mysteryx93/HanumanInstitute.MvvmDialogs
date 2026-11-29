namespace AvaloniaGallery.ViewModels;

/// <summary>
/// Supplies the bound text and close-veto option for the DialogHost overlay.
/// </summary>
public partial class OverlayViewModel : ReactiveObject, IViewClosing
{
    [Reactive]
    public partial bool KeepOpen { get; set; }

    [Reactive]
    public partial bool CollectsText { get; set; }

    [Reactive]
    public partial string Text { get; set; } = string.Empty;

    public void OnClosing(CancelEventArgs e) => e.Cancel = KeepOpen;

    public Task OnClosingAsync(CancelEventArgs e) => Task.CompletedTask;
}
