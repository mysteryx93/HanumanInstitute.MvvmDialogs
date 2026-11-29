namespace AvaloniaGallery.ViewModels;

/// <summary>
/// Supplies text input and lets the user veto closing a Fluent dialog.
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
