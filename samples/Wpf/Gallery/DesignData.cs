using WpfGallery.ViewModels;

namespace WpfGallery;

/// <summary>
/// Provides the view models shown by the designer.
/// </summary>
public static class DesignData
{
    // A design class passes the design tabs below to the constructor.
    public static MainViewModel Main { get; } = new MainViewModelDesign();

    // The view models with a few values filled.
    public static DialogsTabViewModel Dialogs => Composition.Get<DialogsTabViewModel>(x =>
    {
        x.TrackChild(Child);
        x.Message = "Accepted: Example value";
    });

    public static FileDialogsTabViewModel FileDialogs => Composition.Get<FileDialogsTabViewModel>(x => x.Message = "Selected: notes.txt · Filter: Text files");

    public static PromptsTabViewModel Prompts => Composition.Get<PromptsTabViewModel>(x =>
    {
        x.ShowIcon = true;
        x.DialogManager.AllowConcurrentDialogs = true;
        x.Message = "Second: No → First: Yes";
    });

    public static ChildViewModel Child => Composition.Get<ChildViewModel>(x => x.Title = "Child 1");
    public static ModalDialogViewModel ModalDialog => Composition.Get<ModalDialogViewModel>(x => x.Text = "Example value");
}
