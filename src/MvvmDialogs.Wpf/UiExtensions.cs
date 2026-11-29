namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Provides extension methods for WPF.
/// </summary>
public static class UiExtensions
{
    /// <summary>
    /// Runs a synchronous action asynchronously on the UI thread.
    /// </summary>
    /// <param name="action">The action to run asynchronously.</param>
    /// <typeparam name="T">The return type of the action.</typeparam>
    /// <returns>The result of the action.</returns>
    public static Task<T> RunUiAsync<T>(Func<T> action) =>
        Application.Current.Dispatcher.InvokeAsync(action).Task;

    /// <summary>
    /// Runs a synchronous action asynchronously on the UI thread.
    /// </summary>
    /// <param name="action">The action to run asynchronously.</param>
    public static Task RunUiAsync(Action action) =>
        Application.Current.Dispatcher.InvokeAsync(action).Task;

    /// <summary>
    /// Creates a WindowWrapper around specified window.
    /// </summary>
    /// <param name="window">The Window to get a wrapper for.</param>
    /// <returns>A WindowWrapper referencing the window.</returns>
    [return: NotNullIfNotNull("window")]
    public static ViewWrapper? AsWrapper(this Window? window) =>
        window == null
            ? null
            : new ViewWrapper
            {
                Ref = window
            };

    /// <summary>
    /// Converts an IWindow into a WindowWrapper.
    /// </summary>
    /// <param name="window">The IWindow to convert.</param>
    /// <returns>A WindowWrapper referencing the window.</returns>
    [return: NotNullIfNotNull("window")]
    public static ViewWrapper? AsWrapper(this IView? window) =>
        (ViewWrapper?)window;

    /// <summary>
    /// Returns the <see cref="IView"/> RefObj property as a WPF Window.
    /// </summary>
    /// <param name="view">The IView to get the Ref property for.</param>
    /// <returns>The Window held within the IView.</returns>
    public static Window? GetRef(this IView? view)
    {
        if (view is ViewWrapper v)
        {
            return v.Ref;
        }
        return null;
    }

    // Returns the Sync interface of an IFrameworkDialog.
    internal static IDialogFactorySync AsSync(this IDialogFactory factory) =>
        factory as IDialogFactorySync ?? throw new InvalidCastException("IDialogFactory instance doesn't implement IDialogFactorySync.");

    // Returns the Sync interface of an IWindow.
    internal static IViewSync AsSync(this IView window) =>
        window as IViewSync ?? throw new InvalidCastException("IWindow instance doesn't implement IWindowSync.");

    // Returns the Sync interface of an IDialogService.
    internal static IDialogServiceSync AsSync(this IDialogService service) =>
        service as IDialogServiceSync ?? throw new InvalidCastException("IDialogService instance doesn't implement IDialogServiceSync.");

    // Returns the Sync interface of an IDialogManager.
    internal static IDialogManagerSync AsSync(this IDialogManager service) =>
        service as IDialogManagerSync ?? throw new InvalidCastException("IDialogManager instance doesn't implement IDialogManagerSync.");
}
