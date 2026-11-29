using HanumanInstitute.MvvmDialogs.Collections;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using ReactiveUI.Primitives;

namespace MvvmDialogs.Samples.PhotoCraft;

// Opens canvases in one PhotoCraft process and tracks their tabs.
internal partial class PhotoCraftWorkspaceViewModel : ReactiveObject, IViewClosing
{
    private readonly IDialogService _dialogs;
    private PhotoCraftSession? _session;
    private string? _sessionExecutable;
    private bool _executableConfirmed;
    private int _nextCanvas;

    // Creates a launcher and updates its path panel when canvas tabs open or close.
    public PhotoCraftWorkspaceViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        Documents.CollectionChanged += (_, _) => NotifyLauncherState();
    }

    // Gets or sets the executable to use for the next PhotoCraft session.
    [Reactive]
    public partial string? ExecutablePath { get; set; } = PhotoCraftProcess.GetDefaultExecutable();

    // Gets whether the launcher is waiting for the first successful canvas.
    public bool ShowExecutablePicker => !_executableConfirmed && Documents.Count == 0;

    // Gets whether to show the canvas workspace instead of executable setup.
    public bool ShowCanvasWorkspace => !ShowExecutablePicker;

    // Gets the open canvases and the active tab.
    public IWorkspaceCollectionView<PhotoCraftTabViewModel> Documents { get; } =
        new WorkspaceCollectionView<PhotoCraftTabViewModel>();

        public void OnClosing(CancelEventArgs e) => e.Cancel = Documents.Source.Count > 0;

        public async Task OnClosingAsync(CancelEventArgs e) => e.Cancel = !await Documents.RequestCloseAllAsync();

    // Opens a new PhotoCraft canvas from the launcher.
    public ReactiveCommand<RxVoid, RxVoid> NewPhotoCraftCanvasCommand => field ??= ReactiveCommand.CreateFromTask(NewPhotoCraftCanvasAsync);

    // Selects a PhotoCraft executable with the platform's file picker.
    public ReactiveCommand<RxVoid, RxVoid> BrowseExecutableCommand => field ??= ReactiveCommand.CreateFromTask(BrowseExecutableAsync);

    // Shows a launch failure in a message box owned by the launcher.
    internal Task ReportLaunchFailureAsync(string message) =>
        _dialogs.ShowMessageBoxAsync(this, message, "PhotoCraft could not open");

    // Keeps the executable that successfully opened a canvas for this launcher.
    internal void ConfirmExecutable()
    {
        if (_executableConfirmed)
        {
            return;
        }
        _executableConfirmed = true;
        NotifyLauncherState();
    }

    // Keep the setup and workspace views in sync with the launch state.
    private void NotifyLauncherState()
    {
        this.RaisePropertyChanged(nameof(ShowExecutablePicker));
        this.RaisePropertyChanged(nameof(ShowCanvasWorkspace));
    }

    // Keep the existing path when the user cancels the picker.
    private async Task BrowseExecutableAsync()
    {
        using var file = await _dialogs.ShowOpenFileDialogAsync(
            this,
            new OpenFileDialogSettings
            {
                Title = "Select the PhotoCraft executable",
                Filters = OperatingSystem.IsWindows()
                    ? [new FileFilter("Applications", "exe")]
                    : [new FileFilter("All files", "*")]
            });
        if (ShowExecutablePicker && file?.LocalPath is { Length: > 0 } path)
        {
            ExecutablePath = path;
        }
    }

    // Use the configured executable when opening the first canvas.
    private async Task NewPhotoCraftCanvasAsync()
    {
        if (_session == null || ShowExecutablePicker)
        {
            var executable = PhotoCraftProcess.FindExecutable(ExecutablePath);
            if (executable == null)
            {
                await ReportLaunchFailureAsync("PhotoCraft could not be found. Enter its executable path or choose Browse.");
                return;
            }
            if (_session == null || _sessionExecutable != executable)
            {
                _session = new PhotoCraftSession(new PhotoCraftProcess(executable));
                _sessionExecutable = executable;
            }
        }

        var title = $"PhotoCraft {++_nextCanvas}";
        var editor = new PhotoCraftEditorViewModel(new PhotoCraftDocument(_session, title), _dialogs, this);
        var tab = new PhotoCraftTabViewModel(editor, title);
        _dialogs.Show(this, editor);
        Documents.Add(tab);
        if (!editor.IsClosed)
        {
            Documents.CurrentItem = tab;
        }
    }
}
