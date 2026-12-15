namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Provides a sync ShowDialog compatibility method to <see cref="IView"/> in WPF.
/// </summary>
public interface IViewSync
{
    /// <summary>
    /// Opens a window and returns only when the newly opened window is closed.
    /// </summary>
    /// <param name="owner">The owner of the view or dialog.</param>
    void ShowDialog(IView owner);
}
