namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// A view model representing a modal dialog opened using <see cref="DialogServiceBase"/>.
/// </summary>
public interface IModalDialogViewModel : INotifyPropertyChanged
{
    /// <summary>
    /// Gets the dialog result value, which is the value returned by <see cref="IDialogService.ShowDialogAsync"/>.
    /// </summary>
    bool? DialogResult { get; }
}
