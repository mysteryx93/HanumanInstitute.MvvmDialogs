using WpfOokiiFolderPicker.ViewModels;

namespace WpfOokiiFolderPicker;

/// <summary>
/// Provides the view models shown by the designer.
/// </summary>
public static class DesignData
{
    // The view model with a few values filled.
    public static MainViewModel Main => Composition.Get<MainViewModel>(x => x.Result = "C:\\Example");
}
