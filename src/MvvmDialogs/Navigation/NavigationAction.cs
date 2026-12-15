namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Controls how presenting a page changes Back history.
/// </summary>
public enum NavigationAction
{
    /// <summary>
    /// Removes the current page from history once the destination is presented.
    /// </summary>
    Replace,
    
    /// <summary>
    /// Keeps the current page so Back returns to it.
    /// </summary>
    Push,

    /// <summary>
    /// Makes the destination the only page in history once it becomes current.
    /// Pending modal results on retired pages are canceled.
    /// </summary>
    Reset,

    /// <summary>
    /// Opens the destination in a new window whose history starts with it.
    /// Hosts that can't open another window throw NotSupportedException.
    /// </summary>
    NewWindow
}
