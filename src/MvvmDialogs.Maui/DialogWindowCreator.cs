namespace HanumanInstitute.MvvmDialogs.Maui;

/// <summary>
/// Creates a dialog-managed window when MAUI requests a default window.
/// </summary>
/// <typeparam name="TViewModel">The transient root ViewModel for the window.</typeparam>
/// <param name="dialogService">The app's MAUI dialog service.</param>
public sealed class DialogWindowCreator<TViewModel>(IDialogService dialogService) : IWindowCreator
    where TViewModel : INotifyPropertyChanged
{
    /// <inheritdoc />
    public Window CreateWindow(Application app, IActivationState? activationState)
    {
        if (dialogService.DialogManager is not DialogManager manager)
        {
            throw new InvalidOperationException("The dialog window creator requires a MAUI dialog manager.");
        }

        return manager.CreateWindow(dialogService.CreateViewModel<TViewModel>());
    }
}
