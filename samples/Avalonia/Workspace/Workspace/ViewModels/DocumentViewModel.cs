using ReactiveUI.Primitives;

namespace MvvmDialogs.Samples.Workspace.ViewModels;

/// <summary>
/// Holds a document's text and asks before discarding it.
/// </summary>
/// <param name="dialogs">Prompts before discarding document text.</param>
public partial class DocumentViewModel(IDialogService dialogs) : ReactiveObject, ICloseable, IActivable, IViewClosing
{
    public string Title { get; set; } = string.Empty;

    public MainViewModel? Owner { get; set; }
    public event EventHandler? RequestClose;
    public event EventHandler? RequestActivate;

    public ReactiveCommand<RxVoid, RxVoid> CloseDocumentCommand => field ??= ReactiveCommand.Create(CloseDocument);

    private void CloseDocument() => RequestClose?.Invoke(this, EventArgs.Empty);

    [Reactive]
    public partial string? Text { get; set; }
    public void OnClosing(CancelEventArgs e) => e.Cancel = !string.IsNullOrEmpty(Text);
    public async Task OnClosingAsync(CancelEventArgs e)
    {
        RequestActivate?.Invoke(this, EventArgs.Empty);
        e.Cancel = await dialogs.ShowMessageBoxAsync(
            Owner,
            $"Discard the text in {Title}?",
            "Close document",
            MessageBoxButton.YesNo,
            defaultResult: false) != true;
    }
}
