namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Maps view model names to conventional WPF view names.
/// </summary>
/// <remarks>The generator uses the same desktop naming rule as the runtime locator.</remarks>
public static class ViewNamingConvention
{
    /// <summary>
    /// Replaces ViewModel with View in type and namespace names.
    /// </summary>
    /// <param name="viewModelName">The fully qualified view model type name.</param>
    /// <returns>The conventional view type name.</returns>
    public static string GetViewName(string viewModelName) => DesktopViewNamingConvention.GetViewName(viewModelName);
}
