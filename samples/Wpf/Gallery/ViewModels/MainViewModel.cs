using MvvmDialogs.Samples;

namespace WpfGallery.ViewModels;

/// <summary>
/// The gallery's main page, which hosts the tabs.
/// </summary>
public partial class MainViewModel : ReactiveObject
{
    public MainViewModel(DialogsTabViewModel dialogs, FileDialogsTabViewModel fileDialogs, PromptsTabViewModel prompts)
    {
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
}
