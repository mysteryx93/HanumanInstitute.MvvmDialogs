namespace WpfQuickstart.ViewModels;

public class MainViewModelDesign : MainViewModel
{
    public MainViewModelDesign()
        : base(DesignData.CreateDialogs())
    {
        Names.Add("Ada Lovelace");
        Names.Add("Grace Hopper");
    }
}
