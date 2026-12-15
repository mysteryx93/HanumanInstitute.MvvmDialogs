namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Provides sync ShowDialog methods for <see cref="IDialogService"/>.
/// </summary>
public interface IDialogServiceSync
{
    /// <summary>
    /// Displays a modal dialog of a type that is determined by the dialog type locator.
    /// </summary>
    /// <param name="ownerViewModel">A view model that represents the owner window of the dialog.</param>
    /// <param name="viewModel">The view model of the new dialog.</param>
    /// <returns>A nullable value of type <see cref="bool"/> that signifies how a window was closed by the user.</returns>
    /// <exception cref="InvalidOperationException">No view is registered with specified owner view model as data context.</exception>
    bool? ShowDialog(INotifyPropertyChanged ownerViewModel, IModalDialogViewModel viewModel);
}
