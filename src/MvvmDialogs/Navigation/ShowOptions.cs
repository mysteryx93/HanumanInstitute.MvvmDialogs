namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Overrides modeless navigation settings for Show and ShowAsync.
/// A property left null uses the manager's DefaultShowOptions.
/// </summary>
public class ShowOptions
{
    /// <summary>
    /// How the destination changes Back history.
    /// </summary>
    public NavigationHistoryAction? History { get; set; }

    /// <summary>
    /// How the destination retains its native view while inactive.
    /// </summary>
    public NavigationCacheMode? CacheView { get; set; }
}
