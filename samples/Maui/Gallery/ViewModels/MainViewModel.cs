using MvvmDialogs.Samples;
using ReactiveUI.Primitives;

namespace MauiGallery.ViewModels;

/// <summary>
/// Holds the examples that share the gallery window as their dialog owner.
/// </summary>
public class MainViewModel : ReactiveObject
{
    private readonly IDialogService _dialogs;

    /// <summary>
    /// Gives each tab this gallery window as its dialog owner.
    /// </summary>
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

    /// <summary>
    /// Gets the country selection example for this gallery window.
    /// </summary>
    public SelectionViewModel Selection { get; } = new();

    /// <summary>
    /// Opens an independent gallery window.
    /// </summary>
    public ReactiveCommand<RxVoid, RxVoid> NewWindowCommand => field ??= ReactiveCommand.Create(NewWindow);

    private void NewWindow() => _dialogs.Show(null, _dialogs.CreateViewModel<MainViewModel>());
}
