using System.Runtime.CompilerServices;
using System.Threading;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using Microsoft.UI.Xaml.Controls;

namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation;

/// <summary>
/// Presents a window's content dialogs and message boxes in its XAML tree, serializing presentations on the UI dispatcher.
/// Each open dialog joins the navigation's CancellableActions, so Back dismisses it.
/// </summary>
/// <param name="xamlRoot">Completes with the window's XAML root once its pages join the visual tree.</param>
/// <param name="hostLifetime">Canceled when the window closes.</param>
/// <param name="navigation">The window's page stack.</param>
/// <param name="cancellableActions">The navigation's dialogs that Back dismisses.</param>
public class ContentDialogPresenter(
    Task<XamlRoot> xamlRoot,
    CancellationToken hostLifetime,
    NavigationStack<ViewNavigationWrapper, FrameworkElement> navigation,
    CancellableActions cancellableActions)
{
    // WinUI opens one content dialog at a time per UI thread, so windows on the same thread share one popup slot.
    private static readonly ConditionalWeakTable<DispatcherQueue, SemaphoreSlim> s_slots = new();
    private SemaphoreSlim? _popupSlot;
    private ContentDialog? _popup;
    private ContentDialog? _closingPopup;

    /// <summary>
    /// Gets whether this window is presenting a content dialog.
    /// </summary>
    public bool IsOpen => _popup != null;

    /// <summary>
    /// Starts dismissing this window's content dialog, allowing its normal close confirmation.
    /// </summary>
    /// <returns>True when a content dialog was open.</returns>
    public bool Dismiss()
    {
        if (_popup == null)
        {
            return false;
        }
        _popup.Hide();
        return true;
    }

    /// <summary>
    /// Dismisses a content dialog removed by navigation, unless WinUI is already processing its close.
    /// </summary>
    /// <param name="popup">The removed content dialog.</param>
    public void PageRemoved(ContentDialog popup)
    {
        if (popup != _closingPopup)
        {
            popup.Hide();
        }
    }

    /// <summary>
    /// Presents a mapped content dialog and waits for both its navigation result and its WinUI dismissal.
    /// </summary>
    /// <param name="page">The dialog's page in the stack.</param>
    /// <param name="popup">The content dialog.</param>
    /// <param name="owner">The dialog's owner.</param>
    /// <returns>A task that completes when the dialog is dismissed.</returns>
    public async Task ShowPageAsync(ViewNavigationWrapper page, ContentDialog popup, IView owner)
    {
        using var lifetime = new DialogLifetime(owner, hostLifetime);
        await EnterPopupAsync(popup, owner, lifetime.Token);
        try
        {
            await cancellableActions.RunAsync(ShowAsync, popup.Hide);
        }
        finally
        {
            popup.Closing -= Closing;
            Release();
        }

        async Task ShowAsync()
        {
            // The page must join the stack synchronously so the popup opens only for a registered page.
            await navigation.WaitForTransitionAsync(lifetime.Token);
            lifetime.StopObservingOwner();
            popup.Closing += Closing;
            var result = navigation.ShowDialogAsync(page, owner);
            if (navigation.IsOpen(page))
            {
                try
                {
                    await popup.ShowAsync();
                }
                finally
                {
                    if (navigation.IsOpen(page))
                    {
                        navigation.Abandon(page);
                    }
                }
            }
            await result;
        }

        async void Closing(ContentDialog sender, ContentDialogClosingEventArgs args)
        {
            if (args.Cancel || !navigation.IsOpen(page))
            {
                return;
            }
            var deferral = args.GetDeferral();
            _closingPopup = sender;
            try
            {
                args.Cancel = !await navigation.RequestCloseAsync(page);
            }
            catch (Exception error) when (navigation.Logger.LogHandlerFailure(error, "Popup closing"))
            {
            }
            finally
            {
                _closingPopup = null;
                deferral.Complete();
            }
        }
    }

    /// <summary>
    /// Presents a message box in the owner's window and maps the selected button to its result.
    /// </summary>
    /// <param name="owner">The message box's owner.</param>
    /// <param name="settings">The message box settings.</param>
    /// <param name="rightToLeft">Whether to use right-to-left reading order.</param>
    /// <returns>The result of the selected button.</returns>
    public async Task<bool?> ShowMessageBoxAsync(IView owner, MessageBoxSettings settings, bool rightToLeft)
    {
        var yesNo = settings.Button is MessageBoxButton.YesNo or MessageBoxButton.YesNoCancel;
        var cancel = settings.Button is MessageBoxButton.OkCancel or MessageBoxButton.YesNoCancel;
        var popup = new ContentDialog
        {
            Title = settings.Title,
            Content = settings.Icon == MessageBoxImage.None
                ? settings.Content
                : new InfoBar
                {
                    IsOpen = true,
                    IsClosable = false,
                    Message = settings.Content,
                    Severity = settings.Icon switch
                    {
                        MessageBoxImage.Error or MessageBoxImage.Stop => InfoBarSeverity.Error,
                        MessageBoxImage.Warning or MessageBoxImage.Exclamation => InfoBarSeverity.Warning,
                        _ => InfoBarSeverity.Informational
                    }
                },
            PrimaryButtonText = yesNo ? "Yes" : "OK",
            SecondaryButtonText = yesNo ? "No" : string.Empty,
            CloseButtonText = cancel ? "Cancel" : string.Empty,
            DefaultButton = settings.DefaultValue == true ? ContentDialogButton.Primary :
                yesNo && (settings.DefaultValue == false || !cancel) ? ContentDialogButton.Secondary :
                cancel ? ContentDialogButton.Close : ContentDialogButton.Primary,
            FlowDirection = rightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
        };
        var result = await ShowPromptAsync(popup, owner);
        return result == ContentDialogResult.Primary ? true :
            result == ContentDialogResult.Secondary ? false : null;
    }

    // Presents a framework prompt and dismisses it if its owner closes.
    private async Task<ContentDialogResult> ShowPromptAsync(ContentDialog popup, IView owner)
    {
        using var lifetime = new DialogLifetime(owner, hostLifetime);
        await EnterPopupAsync(popup, owner, lifetime.Token);
        try
        {
            using var dismiss = lifetime.Token.Register(popup.Hide);
            return await cancellableActions.RunAsync(async () => await popup.ShowAsync(), popup.Hide);
        }
        finally
        {
            Release();
        }
    }

    // Wait for the root and the previous popup. Retiring the owner cancels either wait.
    private async Task EnterPopupAsync(ContentDialog popup, IView owner, CancellationToken token)
    {
        if (_popup != null && (owner is ViewNavigationWrapper page
                ? page.IsConfirming || ReferenceEquals(page.Ref, _popup)
                : ReferenceEquals(owner.RefObj, _popup)))
        {
            throw new InvalidOperationException("Finish the active content dialog before opening a nested prompt.");
        }
        var root = await xamlRoot.WaitAsync(token);
        _popupSlot ??= s_slots.GetValue(
            DispatcherQueue.GetForCurrentThread() ?? throw new InvalidOperationException("Show content dialogs on the WinUI thread."),
            static _ => new(1, 1));
        await _popupSlot.WaitAsync(token);
        try
        {
            token.ThrowIfCancellationRequested();
            popup.XamlRoot = root;
            _popup = popup;
        }
        catch
        {
            _popupSlot.Release();
            throw;
        }
    }

    // Keep the dispatcher slot until WinUI has finished closing the popup.
    private void Release()
    {
        _popup = null;
        _popupSlot!.Release();
    }
}
