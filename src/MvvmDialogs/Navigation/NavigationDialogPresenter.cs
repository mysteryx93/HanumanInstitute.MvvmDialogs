#if NET6_0_OR_GREATER
namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Presents dialogs within the lifetime of one navigation window and their owning views.
/// </summary>
/// <param name="frameworkReady">The task that completes when the host can present native dialogs.</param>
/// <param name="windowLifetime">The token canceled when the window closes.</param>
/// <remarks>Use one presenter per window and call it on the host's UI thread.</remarks>
public class NavigationDialogPresenter(Task frameworkReady, CancellationToken windowLifetime)
{
    private readonly SemaphoreSlim _frameworkSlot = new(1, 1);

    /// <summary>
    /// Presents a custom modal view and requests its closure if the owner or window closes first.
    /// </summary>
    /// <param name="view">The modal view to present.</param>
    /// <param name="owner">The view that owns the dialog.</param>
    /// <exception cref="ArgumentNullException">The owner is null.</exception>
    /// <exception cref="OperationCanceledException">The presentation was canceled.</exception>
    public async Task ShowCustomDialogAsync(IView view, IView owner)
    {
        using var lifetime = new DialogLifetime(owner, windowLifetime);
        lifetime.Token.ThrowIfCancellationRequested();
        var shown = view.ShowDialogAsync(owner);
        try
        {
            await shown.WaitAsync(lifetime.Token);
        }
        catch (OperationCanceledException) when (lifetime.Token.IsCancellationRequested && !shown.IsCompleted)
        {
            view.Close();
            throw;
        }
    }

    /// <summary>
    /// Waits for the window to be ready, then delegates presentation to the framework dialog factory.
    /// </summary>
    /// <typeparam name="TSettings">The dialog settings type.</typeparam>
    /// <param name="factory">The factory that presents the dialog.</param>
    /// <param name="owner">The view that owns the dialog.</param>
    /// <param name="settings">The settings to pass to the factory.</param>
    /// <param name="serialize">Whether to wait for previous serialized requests to finish.</param>
    /// <returns>The result supplied by the factory.</returns>
    /// <remarks>Owner or window closure cancels the wait. A native dialog already shown can remain open until the factory completes.</remarks>
    /// <exception cref="ArgumentNullException">The owner is null.</exception>
    /// <exception cref="OperationCanceledException">The presentation was canceled.</exception>
    public async Task<object?> ShowFrameworkDialogAsync<TSettings>(IDialogFactory factory, IView owner, TSettings settings, bool serialize)
    {
        using var lifetime = new DialogLifetime(owner, windowLifetime);
        return await PresentAsync(lifetime.Token).WaitAsync(lifetime.Token);

        async Task<object?> PresentAsync(CancellationToken token)
        {
            await frameworkReady.WaitAsync(token);
            if (serialize)
            {
                await _frameworkSlot.WaitAsync(token);
            }

            try
            {
                token.ThrowIfCancellationRequested();
                var result = await factory.ShowDialogAsync(owner, settings);
                // The caller stopped waiting when the owner closed. No one will receive the selection.
                if (token.IsCancellationRequested)
                {
                    if (result is IDialogStorageItem item)
                    {
                        item.Dispose();
                    }
                    else if (result is IReadOnlyList<IDialogStorageItem> items)
                    {
                        foreach (var selection in items)
                        {
                            selection.Dispose();
                        }
                    }
                    token.ThrowIfCancellationRequested();
                }
                return result;
            }
            finally
            {
                if (serialize)
                {
                    _frameworkSlot.Release();
                }
            }
        }
    }
}
#endif
