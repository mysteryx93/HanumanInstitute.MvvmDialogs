using System.Runtime.CompilerServices;

namespace HanumanInstitute.MvvmDialogs.Maui.Toolkit;

// Presents Toolkit popups and delegates every other request down the MAUI factory chain.
internal class ToolkitDialogFactory(IDialogFactory chain) : DialogFactory(chain)
{
    private readonly ConditionalWeakTable<Window, SemaphoreSlim> _popupSlots = new();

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
            var manager = GetDialogManager();
            var model = settings.ViewModel;
            var definition = LocateView(model, owner);
            var popup = new ToolkitPopupView(page, settings.Options, token);
            popup.Initialize(model, definition);
            using var registration = manager.RegisterView(model, popup, owner);
            await popup.ShowDialogAsync(owner);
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
