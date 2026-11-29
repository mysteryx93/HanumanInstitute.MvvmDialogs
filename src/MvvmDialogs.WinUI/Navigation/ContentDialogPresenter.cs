using System.Runtime.CompilerServices;
using System.Threading;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using Microsoft.UI.Xaml.Controls;

namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation;

// Presents this root's popups in its XAML tree, serializing presentations on the UI dispatcher.
internal class ContentDialogPresenter(
    DispatcherQueue dispatcher,
    Task<XamlRoot> xamlRoot,
    CancellationToken hostLifetime,
    NavigationStack<ViewWrapper, FrameworkElement> navigation)
{
    private static readonly ConditionalWeakTable<DispatcherQueue, SemaphoreSlim> s_slots = new();
    private readonly SemaphoreSlim _popupSlot = s_slots.GetValue(dispatcher, static _ => new(1, 1));
    private ContentDialog? _popup;
    private ContentDialog? _closingPopup;

    // Gets whether this root is presenting a content dialog.
    internal bool IsOpen => _popup != null;

    // Starts dismissing this window's popup, allowing its normal close confirmation.
    internal bool Dismiss()
    {
        if (_popup == null)
        {
            return false;
        }
        _popup.Hide();
        return true;
    }

    // Dismisses a popup removed by navigation unless WinUI is already processing its close.
    internal void PageRemoved(ContentDialog popup)
    {
        if (popup != _closingPopup)
        {
            popup.Hide();
        }
    }

    // Presents a mapped dialog and awaits both its navigation result and WinUI dismissal.
    internal async Task ShowPageAsync(ViewWrapper page, ContentDialog popup, IView owner)
    {
        await EnterPopupAsync(popup, owner);
        try
        {
            popup.Closing += Closing;
            var result = navigation.Present(page, owner);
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
        finally
        {
            popup.Closing -= Closing;
            Release();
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
            finally
            {
                _closingPopup = null;
                deferral.Complete();
            }
        }
    }

    // Presents a message box on the owner's root and maps the selected button to its result.
    internal async Task<bool?> ShowMessageBoxAsync(IView owner, MessageBoxSettings settings, bool rightToLeft)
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
        await EnterPopupAsync(popup, owner);
        try
        {
            owner.Closed += OwnerClosed;
            return await popup.ShowAsync();
        }
        finally
        {
            owner.Closed -= OwnerClosed;
            Release();
        }
        void OwnerClosed(object? sender, EventArgs args) => popup.Hide();
    }

    // Wait for the root and the previous popup. Retiring the owner cancels either wait.
    private async Task EnterPopupAsync(ContentDialog popup, IView owner)
    {
        if (_popup != null && (owner is ViewWrapper page
                ? page.IsConfirming || ReferenceEquals(page.Ref, _popup)
                : ReferenceEquals(owner.RefObj, _popup)))
        {
            throw new InvalidOperationException("Finish the active content dialog before opening a nested prompt.");
        }
        using var lifetime = new DialogLifetime(owner, hostLifetime);
        var root = await xamlRoot.WaitAsync(lifetime.Token);
        await _popupSlot.WaitAsync(lifetime.Token);
        try
        {
            lifetime.Token.ThrowIfCancellationRequested();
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
        _popupSlot.Release();
    }
}
