namespace AvaloniaGallery.ViewModels;

/// <summary>
/// The content of the DialogHost overlay, which can collect a text value.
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
