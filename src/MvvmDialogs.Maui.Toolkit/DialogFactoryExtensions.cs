namespace HanumanInstitute.MvvmDialogs.Maui.Toolkit;

/// <summary>
/// Adds CommunityToolkit.Maui popups to the MAUI factory chain.
/// </summary>
public static class DialogFactoryExtensions
{
    /// <summary>
    /// Enables Toolkit popups.
    /// </summary>
    /// <param name="factory">The existing dialog factory to fall back to for other dialogs.</param>
    /// <returns>The new outer dialog factory.</returns>
    public static IDialogFactory AddToolkit(this IDialogFactory factory) =>
        new ToolkitDialogFactory(factory);
}
