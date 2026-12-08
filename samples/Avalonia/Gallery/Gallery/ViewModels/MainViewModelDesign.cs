using AvaloniaGallery.Services;

namespace AvaloniaGallery.ViewModels;

public class MainViewModelDesign : MainViewModel
{
    public MainViewModelDesign(
        IDialogService dialogService, DialogsTabViewModel dialogs,
        FileDialogsTabViewModel fileDialogs, PromptsTabViewModel prompts, ChildViewModel child)
        : base(dialogService, dialogs, fileDialogs, prompts)
    {
        child.Title = "Child 1";
        Dialogs.TrackChild(child);
        Dialogs.Message = "Accepted: Example value";
        FileDialogs.BookmarkName = "notes.txt";
        FileDialogs.Message = "notes.txt · 1,024 bytes";
        Prompts.Presentations.CurrentItem = GalleryPromptFactory.TaskDialog;
        Prompts.ShowIcon = true;
        Prompts.Message = "Second: No · First: Yes";
    }
}
