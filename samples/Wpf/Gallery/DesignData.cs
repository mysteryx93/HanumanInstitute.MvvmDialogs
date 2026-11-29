using Splat;
using WpfGallery.ViewModels;

namespace WpfGallery;

/// <summary>
/// Supplies sample state for the XAML designer.
/// </summary>
public static class DesignData
{
    private static readonly IDependencyResolver s_services = Composition.Configure();

    public static MainViewModel Main
    {
        get
        {
            var model = s_services.GetService<MainViewModel>()!;
            var child = s_services.GetService<ChildViewModel>()!;
            child.Title = "Child 1";
            model.Dialogs.TrackChild(child);
            model.Dialogs.Message = "Modal: Accepted";
            model.FileDialogs.Message = "Selected: notes.txt · Filter: Text files";
            model.Prompts.ShowIcon = true;
            model.Prompts.Message = "Second: No · First: Yes";
            return model;
        }
    }

    public static DialogsTabViewModel Dialogs => Main.Dialogs;
    public static FileDialogsTabViewModel FileDialogs => Main.FileDialogs;
    public static PromptsTabViewModel Prompts => Main.Prompts;

    public static ModalDialogViewModel ModalDialog => s_services.GetService<ModalDialogViewModel>()!;

    public static ChildViewModel Child
    {
        get
        {
            var model = s_services.GetService<ChildViewModel>()!;
            model.Title = "Child 1";
            return model;
        }
    }
}
