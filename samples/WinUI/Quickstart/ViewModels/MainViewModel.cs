namespace MvvmDialogs.Samples.Quickstart.ViewModels;

/// <summary>
/// Adds a name to the list when the dialog is accepted.
/// </summary>
public partial class MainViewModel(IDialogService dialogs) : ObservableObject
{
    public CollectionView<string> Names { get; } = new();

    // Treats Cancel and dismissing the popup as leaving the list alone.
    [RelayCommand]
    private async Task AddNameAsync()
    {
        var dialog = dialogs.CreateViewModel<AddNameViewModel>();
        if (await dialogs.ShowDialogAsync(this, dialog) == true)
        {
            Names.Add(dialog.Name.Trim());
        }
    }
}
