namespace AvaloniaGallery.ViewModels;

/// <summary>
/// The content of the Fluent content dialog and task dialog, which collects a text value.
/// </summary>
public partial class PromptViewModel : ReactiveObject, IViewClosing
{
    [Reactive]
    public partial string? Text { get; set; }

    [Reactive]
    public partial bool KeepOpen { get; set; }

    public void OnClosing(CancelEventArgs e) => e.Cancel = KeepOpen;

    public Task OnClosingAsync(CancelEventArgs e) => Task.CompletedTask;
}
