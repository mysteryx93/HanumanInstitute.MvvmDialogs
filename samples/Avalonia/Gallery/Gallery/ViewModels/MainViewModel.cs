using MvvmDialogs.Samples;

namespace AvaloniaGallery.ViewModels;

/// <summary>
/// The gallery's main page, which hosts the tabs.
/// </summary>
public partial class MainViewModel : ReactiveObject, IViewClosed, IAppPage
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

    public string Title => "Gallery";

    public DialogsTabViewModel Dialogs { get; }
    public FileDialogsTabViewModel FileDialogs { get; }
    public PromptsTabViewModel Prompts { get; }

    public SelectionViewModel Selection { get; } = new();

    public void OnClosed() => FileDialogs.OnClosed();
}
