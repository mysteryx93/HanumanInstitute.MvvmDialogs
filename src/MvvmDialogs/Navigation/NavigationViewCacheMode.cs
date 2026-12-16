namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Controls view retention while a page remains inactive in navigation history.
/// </summary>
public enum NavigationViewCacheMode
{
    /// <summary>
    /// Releases the inactive view so it can be recreated on return.
    /// </summary>
    NoCache,

    /// <summary>
    /// Allows reuse while another reference keeps the inactive view alive.
    /// </summary>
    WeakCache,

    /// <summary>
    /// Retains the inactive view until its page leaves navigation history.
    /// </summary>
    StrongCache
}
