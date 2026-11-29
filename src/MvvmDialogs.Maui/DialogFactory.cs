using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using HanumanInstitute.MvvmDialogs.Maui.Api;
using HanumanInstitute.MvvmDialogs.Maui.Navigation;
#if !WINDOWS
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
#endif

namespace HanumanInstitute.MvvmDialogs.Maui;

/// <summary>
/// Opens MAUI alerts and native file and folder pickers.
/// </summary>
public partial class DialogFactory : IDialogFactory
{
    /// <summary>
    /// Creates a factory with an optional fallback for application-specific dialogs.
    /// </summary>
    /// <param name="chain">The next factory in the chain.</param>
    public DialogFactory(IDialogFactory? chain = null)
    {
        Chain = chain;
        ChainTop = this;
        for (var item = chain; item is DialogFactory factory; item = factory.Chain)
        {
            factory.ChainTop = this;
        }
    }

    /// <summary>
    /// Forces right-to-left reading order for message boxes.
    /// </summary>
    public bool MessageBoxRightToLeft { get; set; }

    /// <inheritdoc />
    public IDialogManager? DialogManager { get; set; }

    /// <inheritdoc />
    public IDialogFactory? Chain { get; }

    /// <inheritdoc />
    public IDialogFactory ChainTop { get; private set; }

    /// <inheritdoc />
    public virtual async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings switch
        {
            MessageBoxSettings message => await ShowMessageBoxAsync(owner, message),
#if WINDOWS
            OpenFileDialogSettings open => await FrameworkDialogsApi.ShowOpenFileDialogAsync(GetRoot(owner).Window, open),
            // Honor existing fallback factories for save and folder requests.
            SaveFileDialogSettings save when Chain == null => await FrameworkDialogsApi.ShowSaveFileDialogAsync(GetRoot(owner).Window, save),
            OpenFolderDialogSettings folder when Chain == null => await FrameworkDialogsApi.ShowOpenFolderDialogAsync(GetRoot(owner).Window, folder),
#else
            OpenFileDialogSettings open => await FrameworkDialogsApi.ShowOpenFileDialogAsync(open, GetFileTypes(open.Filters)),
#endif
#if ANDROID || IOS || MACCATALYST
            SaveFileDialogSettings save when Chain == null => await ShowNativeSavePickerAsync(owner, save),
            OpenFolderDialogSettings folder when Chain == null => await ShowOwnedDialogAsync(
                owner ?? GetRoot(null).RootView, (page, token) => NativeFolderPicker.ShowAsync(page, folder, token)),
#endif
            _ when Chain != null => await Chain.ShowDialogAsync(owner, settings),
            _ => throw new NotSupportedException($"There is no registered MAUI dialog for settings of type {typeof(TSettings).Name}.")
        };

#if ANDROID || IOS || MACCATALYST
    // Uses the native picker for the owner's window and observes the owner's lifetime.
    private Task<IDialogStorageFile?> ShowNativeSavePickerAsync(IView? owner, SaveFileDialogSettings settings)
    {
        settings.SelectedFileType = null;
        var name = NativeSavePicker.GetSuggestedName(settings);
#if ANDROID
        var mimeType = GetFileType(System.IO.Path.GetExtension(name)).MimeType;
        return ShowOwnedDialogAsync(owner ?? GetRoot(null).RootView, (page, token) => NativeSavePicker.ShowAsync(page, settings, name, mimeType, token));
#else
        return ShowOwnedDialogAsync(owner ?? GetRoot(null).RootView, (page, token) => NativeSavePicker.ShowAsync(page, settings, name, token));
#endif
    }
#endif

#if !WINDOWS
    // Uses each platform's filter format when supplied, falling back to an unrestricted picker.
    private FilePickerFileType? GetFileTypes(IList<FileFilter> filters)
    {
        var platform = DeviceInfo.Platform;
        var extensions = filters.SelectMany(filter => filter.Extensions ?? []).ToArray();
        if (extensions.Contains("*"))
        {
            return null;
        }

        var types = extensions.Select(extension =>
            platform == DevicePlatform.Android ? GetFileType(extension).MimeType :
            platform == DevicePlatform.iOS || platform == DevicePlatform.MacCatalyst ? GetFileType(extension).AppleType :
            "." + extension.TrimStart('.')).OfType<string>().Distinct().ToArray();
        return types.Length == 0 || types.Contains("*") || types.Contains("*/*")
            ? null
            : new FilePickerFileType(
                new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    [platform] = types
                });
    }
#endif

    // Uses the registered page and the owner's effective reading direction.
    private Task<bool?> ShowMessageBoxAsync(IView? owner, MessageBoxSettings settings)
    {
        var page = GetRoot(owner).Page;
        var direction = MessageBoxRightToLeft
            ? FlowDirection.RightToLeft
            : (owner is ViewWrapper entry ? entry.Ref : owner?.RefObj) is VisualElement { FlowDirection: not FlowDirection.MatchParent } view
                ? view.FlowDirection
                : page.FlowDirection;
        return FrameworkDialogsApi.ShowMessageBoxAsync(page, settings, direction);
    }

    // Returns the manager that owns this factory chain.
    protected DialogManager GetDialogManager() =>
        DialogManager as DialogManager ?? ChainTop.DialogManager as DialogManager ??
        throw new InvalidOperationException("A MAUI dialog manager is required.");

    // Presents an add-on dialog on the owner's page with a cancellation signal for owner or window closure.
    protected async Task<TResult> ShowOwnedDialogAsync<TResult>(
        IView owner,
        Func<Page, CancellationToken, Task<TResult>> show)
    {
        var root = GetRoot(owner);
        using var lifetime = root.ObserveLifetime(owner);
        return await show(root.Page, lifetime.Token);
    }

    // Locates the view for an add-on dialog model using the configured MAUI view locator.
    protected ViewDefinition LocateView(INotifyPropertyChanged model, IView owner) =>
        GetDialogManager().LocateView(model, owner.ViewModel);

    // Resolves the window or page associated with the dialog owner's navigation root.
    private NavigationRoot GetRoot(IView? owner) => GetDialogManager().GetRoot(owner);
}
