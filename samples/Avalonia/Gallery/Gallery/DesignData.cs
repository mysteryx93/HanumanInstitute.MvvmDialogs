using AvaloniaGallery.Services;
using AvaloniaGallery.ViewModels;

namespace AvaloniaGallery;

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

    public static FileDialogsTabViewModel FileDialogs => Composition.Get<FileDialogsTabViewModel>(x =>
    {
        x.BookmarkName = "notes.txt";
        x.Message = "notes.txt · 1,024 bytes";
    });

    public static PromptsTabViewModel Prompts => Composition.Get<PromptsTabViewModel>(x =>
    {
        x.Presentations.CurrentItem = GalleryPromptFactory.TaskDialog;
        x.ShowIcon = true;
        x.DialogManager.AllowConcurrentDialogs = true;
        x.Message = "Second: No → First: Yes";
    });

    public static ChildViewModel Child => Composition.Get<ChildViewModel>(x => x.Title = "Child 1");
    public static ModalDialogViewModel ModalDialog => Composition.Get<ModalDialogViewModel>(x => x.Text = "Example value");
    public static PromptViewModel Prompt => Composition.Get<PromptViewModel>(x => x.Text = "Example value");

    public static OverlayViewModel Overlay => Composition.Get<OverlayViewModel>(x =>
    {
        x.CollectsText = true;
        x.Text = "Example value";
    });
}
