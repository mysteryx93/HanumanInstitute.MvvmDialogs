namespace WpfOokiiFolderPicker.ViewModels;

/// <summary>
/// Selects a folder through the dialog service.
/// </summary>
public partial class MainViewModel(IDialogService dialogs) : ObservableObject
{
    [ObservableProperty]
    public partial string Result { get; set; } = string.Empty;

    [RelayCommand]
    private async Task SelectFolderAsync()
    {
        using var folder = await dialogs.ShowOpenFolderDialogAsync(this);
        Result = folder?.Path.ToString() ?? "Cancelled.";
    }
}
