using AvaloniaQuickstart.ViewModels;

namespace AvaloniaQuickstart;

public static class DesignData
{
    private static readonly ServiceProvider s_services = Composition.Configure();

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
