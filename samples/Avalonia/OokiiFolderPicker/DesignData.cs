using OokiiFolderPicker.ViewModels;

namespace OokiiFolderPicker;

public static class DesignData
{
    public static MainViewModel Main => new(new DialogService(new DialogManager()))
    {
        Result = "C:\\Example"
    };
}
