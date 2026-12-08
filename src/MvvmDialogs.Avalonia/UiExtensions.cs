using System.Diagnostics.CodeAnalysis;

namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Extension methods.
/// </summary>
public static class UiExtensions
{
    /// <summary>
    /// Creates a ViewWrapper around specified window.
    /// </summary>
    /// <param name="window">The Window to get a wrapper for.</param>
    /// <returns>A ViewWrapper referencing the window.</returns>
    [return: NotNullIfNotNull("window")]
    public static ViewWrapper? AsWrapper(this Window? window) =>
        window == null
            ? null
            : new ViewWrapper
            {
                Ref = window
            };

    /// <summary>
    /// Creates a ViewNavigationWrapper around specified user control.
    /// </summary>
    /// <param name="view">The UserControl to get a wrapper for.</param>
    /// <param name="navigationManager">The <see cref="INavigationManager"/> to set.</param>
    /// <param name="closingHandler">An optional handler for close requests made through the wrapper.</param>
    /// <returns>A wrapper for a user control with an <see cref="INotifyPropertyChanged"/> data context, or null.</returns>
    public static ViewNavigationWrapper? AsWrapper(this UserControl? view, INavigationManager navigationManager, ViewClosingHandler? closingHandler)
    {
        if (view?.DataContext is not INotifyPropertyChanged viewModel)
        {
            return null;
        }
        if (navigationManager is NavigationManager manager)
        {
            var existing = manager.Stack.FindOpenView(viewModel);
            if (existing != null && ReferenceEquals(existing.Ref, view) &&
                (closingHandler == null || Equals(closingHandler, existing.ClosingHandler)))
            {
                return existing;
            }
        }
        var wrapper = new ViewNavigationWrapper(navigationManager, closingHandler);
        wrapper.InitializeExisting(viewModel, view);
        return wrapper;
    }

    /// <summary>
    /// Returns the view's <see cref="IView.RefObj"/> when it is an Avalonia control.
    /// </summary>
    /// <param name="view">The view whose owner control is required.</param>
    /// <returns>The control stored in RefObj, or null.</returns>
    public static ContentControl? GetRef(this IView? view) => view?.RefObj as ContentControl;

    /// <summary>
    /// Gets the Avalonia top level that hosts the specified dialog owner.
    /// </summary>
    /// <param name="dialogs">The dialog service managing the owner.</param>
    /// <param name="owner">The view model of a window or navigation page.</param>
    /// <returns>The owner's top level, or null if there is no attached owner view.</returns>
    public static TopLevel? GetTopLevel(this IDialogService dialogs, INotifyPropertyChanged owner)
    {
        var view = dialogs.DialogManager.FindViewByViewModel(owner);
        return TopLevel.GetTopLevel(view.GetOverlayOwner());
    }

    /// <summary>
    /// Runs a synchronous action asynchronously on the UI thread.
    /// </summary>
    /// <param name="action">The action to run asynchronously.</param>
    /// <typeparam name="T">The return type of the action.</typeparam>
    /// <returns>The result of the action.</returns>
    public static Task<T> RunUiAsync<T>(Func<T> action) => RunUiAsync(Dispatcher.UIThread, action, default);

    // Queues an action at the specified priority and returns a task for its result.
    internal static Task<T> RunUiAsync<T>(IDispatcher dispatcher, Func<T> action, DispatcherPriority priority)
    {
        if (dispatcher is Dispatcher nativeDispatcher)
        {
            return nativeDispatcher.InvokeAsync(action, priority).GetTask();
        }

        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        dispatcher.Post(
            () =>
            {
                try
                {
                    completion.SetResult(action());
                }
                catch (Exception ex)
                {
                    completion.SetException(ex);
                }
            },
            priority);
        return completion.Task;
    }
}
