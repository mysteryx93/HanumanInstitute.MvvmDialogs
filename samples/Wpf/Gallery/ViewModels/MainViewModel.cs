using MvvmDialogs.Samples;

namespace WpfGallery.ViewModels;

public partial class MainViewModel : ReactiveObject
{
    private readonly IDialogService _dialogs;

    public MainViewModel(IDialogService dialogService, DialogsTabViewModel dialogs, FileDialogsTabViewModel fileDialogs, PromptsTabViewModel prompts)
    {
        _dialogs = dialogService;
        Dialogs = dialogs;
        FileDialogs = fileDialogs;
        Prompts = prompts;
        Dialogs.Owner = this;
        FileDialogs.Owner = this;
        Prompts.Owner = this;
    }

    public DialogsTabViewModel Dialogs { get; }
    public FileDialogsTabViewModel FileDialogs { get; }
    public PromptsTabViewModel Prompts { get; }

    public SelectionViewModel Selection { get; } = new();

    // Opens a separate gallery with its own view models.
    [ReactiveCommand]
    private void NewWindow() => _dialogs.Show(null, _dialogs.CreateViewModel<MainViewModel>());
}
