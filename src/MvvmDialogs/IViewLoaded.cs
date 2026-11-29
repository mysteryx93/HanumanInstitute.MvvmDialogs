namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Receives the ViewModel's initial load notification for each lifecycle.
/// </summary>
public interface IViewLoaded
{
    /// <summary>
    /// Called once when the ViewModel is first presented or added to a workspace.
    /// After closure, reopening or adding the same instance starts a new lifecycle.
    /// </summary>
    void OnLoaded();
}
