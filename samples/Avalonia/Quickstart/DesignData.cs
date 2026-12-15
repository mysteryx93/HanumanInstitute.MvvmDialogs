using AvaloniaQuickstart.ViewModels;

namespace AvaloniaQuickstart;

/// <summary>
/// Provides the view models shown by the designer.
/// </summary>
public static class DesignData
{
    // The view models with a few values filled.
    public static MainViewModel Main => Composition.Get<MainViewModel>(x =>
    {
        x.Names.Add("Ada Lovelace");
        x.Names.Add("Grace Hopper");
    });

    public static AddNameViewModel AddName => Composition.Get<AddNameViewModel>(x => x.Name = "Katherine Johnson");
}
