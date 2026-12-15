namespace MvvmDialogs.Samples;

/// <summary>
/// Names a page in the navigation history.
/// </summary>
public interface IAppPage
{
    /// <summary>
    /// Gets the page title.
    /// </summary>
    string Title { get; }

    /// <summary>
    /// Gets the title of a page model, or its type name without the ViewModel suffix.
    /// </summary>
    /// <param name="model">The page model.</param>
    static string TitleOf(object? model) => model switch
    {
        IAppPage page => page.Title,
        null => string.Empty,
        _ => model.GetType().Name.Replace("ViewModel", string.Empty)
    };
}
