using MvvmDialogs.Samples;

namespace AvaloniaGallery.ViewModels;

/// <summary>
/// Hosts the gallery's dialog, picker, prompt, and selection examples.
/// </summary>
public partial class MainViewModel : ReactiveObject, IViewClosed
{
    private readonly IDialogService _dialogs;

    public MainViewModel(IDialogService dialogService, DialogsTabViewModel dialogs, FileDialogsTabViewModel fileDialogs, PromptsTabViewModel prompts)
    {
        _dialogs = dialogService;
        Dialogs = dialogs;
        FileDialogs = fileDialogs;
        Prompts = prompts;
        dialogs.Owner = this;
        fileDialogs.Owner = this;
        prompts.Owner = this;
    }

    public DialogsTabViewModel Dialogs { get; }
    public FileDialogsTabViewModel FileDialogs { get; }
    public PromptsTabViewModel Prompts { get; }

    /// <summary>
    /// Gets the country selection example for this gallery window.
    /// </summary>
    public SelectionViewModel Selection { get; } = new();

    // Opens a separate gallery with its own view models.
    [ReactiveCommand]
    private void NewWindow() => _dialogs.Show(null, _dialogs.CreateViewModel<MainViewModel>());

    public void OnClosed() => FileDialogs.OnClosed();
}
