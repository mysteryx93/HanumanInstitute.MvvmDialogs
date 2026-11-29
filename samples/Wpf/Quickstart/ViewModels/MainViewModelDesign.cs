namespace WpfQuickstart.ViewModels;

/// <summary>
/// Populates the main window with sample names for the XAML designer.
/// </summary>
public class MainViewModelDesign : MainViewModel
{
    public MainViewModelDesign()
        : base(DesignData.CreateDialogs())
    {
        Names.Add("Ada Lovelace");
        Names.Add("Grace Hopper");
    }
}
