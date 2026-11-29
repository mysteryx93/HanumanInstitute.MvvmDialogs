using AvaloniaGallery.ViewModels;
using Splat;

namespace AvaloniaGallery;

/// <summary>
/// Supplies sample state for the XAML previewer.
/// </summary>
public static class DesignData
{
    private static readonly IDependencyResolver s_services = Composition.Configure();

    public static MainViewModel Main => s_services.GetService<MainViewModel>()!;

    public static DialogsTabViewModel Dialogs => Main.Dialogs;
    public static FileDialogsTabViewModel FileDialogs => Main.FileDialogs;
    public static PromptsTabViewModel Prompts => Main.Prompts;

    public static ChildViewModel Child
    {
        get
        {
            var model = s_services.GetService<ChildViewModel>()!;
            model.Title = "Child 1";
            return model;
        }
    }

    public static EntryViewModel Entry
    {
        get
        {
            var model = s_services.GetService<EntryViewModel>()!;
            model.Text = "Example value";
            return model;
        }
    }

    public static PromptViewModel Prompt
    {
        get
        {
            var model = s_services.GetService<PromptViewModel>()!;
            model.Text = "Example value";
            return model;
        }
    }

    public static OverlayViewModel Overlay
    {
        get
        {
            var model = s_services.GetService<OverlayViewModel>()!;
            model.CollectsText = true;
            model.Text = "Example value";
            return model;
        }
    }
}
