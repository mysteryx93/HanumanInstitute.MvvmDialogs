#if NET6_0_OR_GREATER
namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Presents dialogs within the lifetime of one navigation window and their owning views.
/// </summary>
internal class NavigationDialogPresenter(Task frameworkReady, CancellationToken windowLifetime)
{
    private readonly SemaphoreSlim _frameworkSlot = new(1, 1);

    /// <summary>
    /// Presents a custom modal view and closes it if its owner or window closes while it is pending.
    /// </summary>
    /// <exception cref="OperationCanceledException">The presentation is canceled.</exception>
    internal async Task ShowCustomDialogAsync(IView view, IView owner)
    {
        using var lifetime = new DialogLifetime(owner, windowLifetime);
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
    /// Waits for the window and presents a framework dialog, optionally queuing behind other requests.
    /// </summary>
    /// <exception cref="OperationCanceledException">The presentation is canceled.</exception>
    internal async Task<object?> ShowFrameworkDialogAsync<TSettings>(
        IDialogFactory factory, IView owner, TSettings settings, bool serialize)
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
                return await factory.ShowDialogAsync(owner, settings);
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
