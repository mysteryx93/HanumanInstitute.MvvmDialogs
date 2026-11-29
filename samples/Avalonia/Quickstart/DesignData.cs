using AvaloniaQuickstart.ViewModels;

namespace AvaloniaQuickstart;

/// <summary>
/// Supplies sample state to the quickstart views in the XAML designer.
/// </summary>
public static class DesignData
{
    private static readonly ServiceProvider s_services = Composition.Configure();

    /// <summary>
    /// Creates the sample list for the main window.
    /// </summary>
    public static MainViewModel Main
    {
        get
        {
            var model = s_services.GetRequiredService<MainViewModel>();
            model.Names.Add("Ada Lovelace");
            model.Names.Add("Grace Hopper");
            return model;
        }
    }

    /// <summary>
    /// Creates a name entry with example text.
    /// </summary>
    public static AddNameViewModel AddName
    {
        get
        {
            var model = s_services.GetRequiredService<AddNameViewModel>();
            model.Name = "Katherine Johnson";
            return model;
        }
    }
}
