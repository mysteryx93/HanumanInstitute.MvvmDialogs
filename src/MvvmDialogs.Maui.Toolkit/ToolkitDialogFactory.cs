using System.Runtime.CompilerServices;

namespace HanumanInstitute.MvvmDialogs.Maui.Toolkit;

/// <summary>
/// Presents Toolkit popups and delegates other requests to the MAUI factory chain.
/// </summary>
/// <param name="chain">The next dialog factory.</param>
public class ToolkitDialogFactory(IDialogFactory chain) : DialogFactory(chain)
{
    private readonly ConditionalWeakTable<Window, SemaphoreSlim> _popupSlots = new();

    /// <inheritdoc />
    public override async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings switch
        {
            PopupSettings popup => await ShowPopupAsync(RequireOwner(owner), popup),
            _ => await Chain!.ShowDialogAsync(owner, settings)
        };

    // Binds the popup request to the registered owner's lifetime.
    private Task<bool?> ShowPopupAsync(IView owner, PopupSettings settings) =>
        ShowOwnedDialogAsync(owner, (page, token) => PresentPopupAsync(owner, page, settings, token));

    // Serializes Toolkit popups in this window and registers the mapped content as a managed view.
    private async Task<bool?> PresentPopupAsync(IView owner, Page page, PopupSettings settings, CancellationToken token)
    {
        var window = page.Window ?? throw new InvalidOperationException("The popup owner has no MAUI window.");
        var slot = _popupSlots.GetValue(window, static _ => new(1, 1));
        await slot.WaitAsync(token);
        try
        {
            var model = settings.ViewModel;
            var definition = LocateView(model, owner);
            var popup = new ToolkitPopupView(page, settings.Options, token);
            popup.Initialize(model, definition);
            await ShowRegisteredDialogAsync(owner, popup);
            return popup.Result;
        }
        finally
        {
            slot.Release();
        }
    }

    // The MAUI manager supplies the root view even when the caller omits an owner.
    private static IView RequireOwner(IView? owner) =>
        owner ?? throw new InvalidOperationException("A registered MAUI owner is required.");
}
