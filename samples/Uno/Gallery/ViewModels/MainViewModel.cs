using MvvmDialogs.Samples;

namespace UnoGallery.ViewModels;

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

    public bool CanOpenNewWindow => !OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS() && !OperatingSystem.IsBrowser();

    public DialogsTabViewModel Dialogs { get; }
    public FileDialogsTabViewModel FileDialogs { get; }
    public PromptsTabViewModel Prompts { get; }

    public SelectionViewModel Selection { get; } = new();

    // Opens an independent gallery window.
    [ReactiveCommand]
    private void NewWindow() => _dialogs.Show(null, _dialogs.CreateViewModel<MainViewModel>());
}
