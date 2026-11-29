using ReactiveUI.Primitives;

namespace MvvmDialogs.Samples.PhotoCraft;

// Relays the dock workspace's close request to its external editor.
// The editor displayed and controlled by the tab.
// The canvas title shown in the launcher.
internal class PhotoCraftTabViewModel(PhotoCraftEditorViewModel editor, string title) :
    ReactiveObject, ICloseable, IActivable, IViewLoaded, IViewClosing, IViewClosed
{
    // Gets the editor commands and canvas state displayed by the tab.
    public PhotoCraftEditorViewModel Editor { get; } = editor;

    // Gets the canvas title shown in the tab list.
    public string Title { get; } = title;

        public event EventHandler? RequestClose;

        public event EventHandler? RequestActivate;

    // Asks the workspace to close the tab and its external canvas.
    public ReactiveCommand<RxVoid, RxVoid> CloseDocumentCommand => field ??= ReactiveCommand.Create(CloseDocument);

    private void CloseDocument() => RequestClose?.Invoke(this, EventArgs.Empty);

        public void OnLoaded()
    {
        Editor.Closed += OnEditorClosed;
        if (Editor.IsClosed)
        {
            CloseDocument();
        }
    }

        public void OnClosed() => Editor.Closed -= OnEditorClosed;

    // Retire the tab when the canvas closes directly in PhotoCraft.
    private void OnEditorClosed(object? sender, EventArgs e) => CloseDocument();

        public void OnClosing(CancelEventArgs e) => e.Cancel = !Editor.IsClosed;

        public async Task OnClosingAsync(CancelEventArgs e)
    {
        RequestActivate?.Invoke(this, EventArgs.Empty);
        e.Cancel = !await Editor.RequestCloseAsync();
    }
}
