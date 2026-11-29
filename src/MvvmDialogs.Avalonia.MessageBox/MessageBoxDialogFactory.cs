using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

// ReSharper disable CheckNamespace

namespace HanumanInstitute.MvvmDialogs.Avalonia.MessageBox;

/// <summary>
/// Displays Avalonia message boxes as windows or popups.
/// </summary>
/// <param name="chain">The fallback factory for other dialogs.</param>
public class MessageBoxDialogFactory(IDialogFactory? chain = null) : DialogFactoryBase(chain)
{
    /// <summary>
    /// Gets or sets the message box type to show.
    /// </summary>
    public MessageBoxMode Mode { get; set; }

    /// <inheritdoc />
    public override async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings switch
        {
            MessageBoxSettings s => await ShowMessageBoxDialogAsync(owner, s).ConfigureAwait(true),
            _ => await base.ShowDialogAsync(owner, settings).ConfigureAwait(true)
        };

    private async Task<bool?> ShowMessageBoxDialogAsync(IView? owner, MessageBoxSettings settings)
    {
        var ownerControl = owner.GetOverlayOwner();
        if (Mode == MessageBoxMode.Popup && ownerControl == null)
        {
            throw new InvalidOperationException("A message box requires a dialog owner.");
        }
        var dialog = MessageBoxManager.GetMessageBoxStandard(
            new()
            {
                ContentTitle = settings.Title,
                ContentMessage = settings.Content,
                ButtonDefinitions = SyncButton(settings.Button),
                Icon = SyncIcon(settings.Icon),
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                EnterDefaultButton = SyncDefaultEnter(settings.Button, settings.DefaultValue),
                EscDefaultButton = SyncDefaultEsc(settings.Button)
            });
        var result = Mode == MessageBoxMode.Popup ? await owner.WithOverlaySurfaceAsync(dialog.ShowAsPopupAsync, dialog.Close, ButtonResult.Cancel) :
            (ownerControl as Window ?? TopLevel.GetTopLevel(ownerControl) as Window) is { } window ? await dialog.ShowWindowDialogAsync(window) :
            throw new InvalidCastException("Owner must be of type Window.");

        return result switch
        {
            ButtonResult.Yes => true,
            ButtonResult.Ok => true,
            ButtonResult.No => false,
            ButtonResult.Cancel => null,
            _ => null
        };
    }

    // Convert platform-agnostic types into Win32 types.

    private static ButtonEnum SyncButton(MessageBoxButton value) =>
        (value) switch
        {
            MessageBoxButton.Ok => ButtonEnum.Ok,
            MessageBoxButton.YesNo => ButtonEnum.YesNo,
            MessageBoxButton.OkCancel => ButtonEnum.OkCancel,
            MessageBoxButton.YesNoCancel => ButtonEnum.YesNoCancel,
            _ => ButtonEnum.Ok
        };

    private static Icon SyncIcon(MessageBoxImage value) =>
        (value) switch
        {
            MessageBoxImage.None => Icon.None,
            MessageBoxImage.Error => Icon.Error,
            MessageBoxImage.Exclamation => Icon.Warning,
            MessageBoxImage.Information => Icon.Info,
            MessageBoxImage.Stop => Icon.Stop,
            MessageBoxImage.Warning => Icon.Warning,
            _ => Icon.None
        };

    private static ClickEnum SyncDefaultEnter(MessageBoxButton buttons, bool? value) =>
        buttons switch
        {
            MessageBoxButton.Ok => ClickEnum.Ok,
            MessageBoxButton.OkCancel => value == true ? ClickEnum.Ok : ClickEnum.Cancel,
            MessageBoxButton.YesNo => value == true ? ClickEnum.Yes : ClickEnum.No,
            MessageBoxButton.YesNoCancel => value switch
            {
                true => ClickEnum.Yes,
                false => ClickEnum.No,
                null => ClickEnum.Cancel
            },
            _ => ClickEnum.Default
        };

    private static ClickEnum SyncDefaultEsc(MessageBoxButton buttons) =>
        buttons switch
        {
            MessageBoxButton.Ok => ClickEnum.Ok,
            MessageBoxButton.OkCancel => ClickEnum.Cancel,
            MessageBoxButton.YesNo => ClickEnum.No,
            MessageBoxButton.YesNoCancel => ClickEnum.Cancel,
            _ => ClickEnum.Default
        };
}
