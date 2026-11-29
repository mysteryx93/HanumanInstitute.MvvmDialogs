using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using ReactiveUI.Primitives;

namespace MvvmDialogs.Samples.PhotoCraft;

// Exposes the commands and current canvas state of one external editor.
// The canvas controlled by the tab.
// Opens the save picker in the DockPanel window.
// The ViewModel of the launcher window.
internal partial class PhotoCraftEditorViewModel(PhotoCraftDocument document, IDialogService dialogs, PhotoCraftWorkspaceViewModel owner)
    : ReactiveObject, IViewLoaded, IViewClosed, ICloseable, IActivable
{
    private TaskCompletionSource<bool>? _close;
    private TaskCompletionSource? _operation = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal PhotoCraftDocument Document { get; } = document;
    internal bool IsClosed { get; private set; }

    [Reactive]
    public partial bool CanEdit { get; private set; }
    [Reactive]
    public partial bool CanUndo { get; private set; }
    [Reactive]
    public partial bool CanRedo { get; private set; }
    [Reactive]
    public partial int ImageWidth { get; private set; }
    [Reactive]
    public partial int ImageHeight { get; private set; }
    [Reactive]
    public partial string Caption { get; set; } = "Drawing with PhotoCraft";
    [Reactive]
    public partial string Status { get; private set; } = "Starting PhotoCraft…";

    // Adds a rectangle to the canvas.
    public ReactiveCommand<RxVoid, RxVoid> AddRectangleCommand => field ??= ReactiveCommand.CreateFromTask(AddRectangleAsync);

    // Adds the caption to the canvas.
    public ReactiveCommand<RxVoid, RxVoid> AddTextCommand => field ??= ReactiveCommand.CreateFromTask(AddTextAsync);

    // Draws a brush stroke on a new layer.
    public ReactiveCommand<RxVoid, RxVoid> DrawStrokeCommand => field ??= ReactiveCommand.CreateFromTask(DrawStrokeAsync);

    // Undoes the last canvas edit.
    public ReactiveCommand<RxVoid, RxVoid> UndoCommand => field ??= ReactiveCommand.CreateFromTask(UndoAsync);

    // Restores an undone canvas edit.
    public ReactiveCommand<RxVoid, RxVoid> RedoCommand => field ??= ReactiveCommand.CreateFromTask(RedoAsync);

    // Brings the PhotoCraft canvas forward.
    public ReactiveCommand<RxVoid, RxVoid> ShowPhotoCraftCommand => field ??= ReactiveCommand.Create(ShowPhotoCraft);

    // Reads the canvas state again.
    public ReactiveCommand<RxVoid, RxVoid> RefreshCommand => field ??= ReactiveCommand.CreateFromTask(RefreshAsync);

    // Prompts for a destination and exports a PNG.
    public ReactiveCommand<RxVoid, RxVoid> ExportPngCommand => field ??= ReactiveCommand.CreateFromTask(ExportPngAsync);

        public event EventHandler? RequestClose;

        public event EventHandler? RequestActivate;

    // Signals that the external canvas has closed.
    internal event EventHandler? Closed;

        public void OnLoaded()
    {
        Status = "PhotoCraft is open in a separate window.";
        CompleteOperation();
    }

        public void OnClosed()
    {
        if (IsClosed)
        {
            return;
        }
        IsClosed = true;
        CompleteOperation();
        _close?.TrySetResult(true);
        Closed?.Invoke(this, EventArgs.Empty);
    }

    internal void ReportStatus(string status) => Status = status;

    // Confirms that the launcher's executable opened a canvas.
    internal void ReportCanvasOpened() => owner.ConfirmExecutable();

    // Reports the launch failure through the launcher.
    internal Task ReportLaunchFailureAsync(string status) => owner.ReportLaunchFailureAsync(status);

    internal async Task RefreshCanvasAsync()
    {
        (ImageWidth, ImageHeight, CanUndo, CanRedo) = await Document.ReadStateAsync();
    }

    internal async Task<bool> RequestCloseAsync()
    {
        if (IsClosed)
        {
            return true;
        }
        if (_close != null)
        {
            return await _close.Task;
        }
        var close = _close = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CanEdit = false;
        try
        {
            if (_operation is { } operation)
            {
                Status = "Close will continue after PhotoCraft finishes the current operation.";
                await operation.Task;
            }
            if (IsClosed)
            {
                return true;
            }

            RequestClose?.Invoke(this, EventArgs.Empty);
            return await close.Task;
        }
        finally
        {
            _close = null;
            CanEdit = !IsClosed;
        }
    }

    internal void CancelClose(string status)
    {
        Status = status;
        _close?.TrySetResult(false);
    }

    private Task AddRectangleAsync() => EditAsync(editor => editor.ExecuteAsync(
        "shape.create",
        new
        {
            kind = "rect",
            rect = new[]
            {
                40, 48, 200, 120
            },
            fill = "#2266aa",
            name = "DockPanel rectangle"
        }));

    private Task AddTextAsync() => EditAsync(editor => editor.ExecuteAsync(
        "type.create",
        new
        {
            x = 40,
            y = 216,
            text = Caption,
            size = 28,
            color = "#1e293b",
            name = "DockPanel text"
        }));

    private Task DrawStrokeAsync() => EditAsync(editor => editor.PlayActionAsync(
        "Draw brush stroke",
        singleUndo: true,
        target: Document,
        ("layer.new.layer", new
        {
            name = "DockPanel brush stroke"
        }),
        ("paint.stroke", new
        {
            points = new double[][]
            {
                [44, 332, 0.6], [90, 312, 1], [145, 342, 1], [200, 316, 0.6]
            },
            size = 12,
            color = "#d45132",
            target = "pixels"
        })));

    private Task UndoAsync() => EditAsync(editor => editor.ExecuteAsync("edit.undo"));

    private Task RedoAsync() => EditAsync(editor => editor.ExecuteAsync("edit.redo"));

    private void ShowPhotoCraft() => RequestActivate?.Invoke(this, EventArgs.Empty);

    private Task RefreshAsync() => RunAsync(() => Task.CompletedTask);

    private Task ExportPngAsync() => RunAsync(async () =>
    {
        using var file = await dialogs.ShowSaveFileDialogAsync(
            owner,
            new SaveFileDialogSettings
            {
                Title = "Export PhotoCraft canvas",
                DefaultExtension = ".png",
                Filters = [new FileFilter("PNG image", "png")]
            });
        if (file != null)
        {
            await Document.ExportPngAsync(file);
            Status = $"Exported {file.Name}. Use PhotoCraft to save an editable document.";
        }
    });

    private Task EditAsync(Func<PhotoCraftSession, Task> operation) => RunAsync(() => Document.EditAsync(operation));

    private async Task RunAsync(Func<Task> operation)
    {
        if (!CanEdit)
        {
            return;
        }

        _operation = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CanEdit = false;
        Status = "PhotoCraft is open in a separate window.";
        try
        {
            await operation();
            await RefreshCanvasAsync();
        }
        catch (Exception error) when (!IsClosed)
        {
            Status = $"PhotoCraft: {error.Message}";
        }
        catch (Exception) when (IsClosed)
        {
            // The editor can exit while an operation is in flight.
        }
        finally
        {
            CompleteOperation();
        }
    }

    // Resume a deferred close after startup or editing releases the editor.
    private void CompleteOperation()
    {
        var operation = _operation;
        _operation = null;
        CanEdit = !IsClosed && _close == null;
        operation?.TrySetResult();
    }
}
