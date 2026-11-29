namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Maps view model names to conventional Avalonia view names.
/// </summary>
/// <remarks>Generated and runtime mappings use the same naming rule.</remarks>
public static class ViewNamingConvention
{
    /// <summary>
    /// Gets the conventional view name or its desktop window variant.
    /// </summary>
    /// <param name="viewModelName">The fully qualified view model type name.</param>
    /// <param name="navigation">True for the conventional view name, or false for the desktop window variant.</param>
    /// <returns>The conventional view type name.</returns>
    public static string GetViewName(string viewModelName, bool navigation)
    {
        return navigation ? DesktopViewNamingConvention.GetViewName(viewModelName) : DesktopViewNamingConvention.GetWindowName(viewModelName);
    }
}
