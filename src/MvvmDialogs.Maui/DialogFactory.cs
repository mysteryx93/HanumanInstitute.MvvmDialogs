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
public partial class DialogFactory : DialogFactoryBase
{
    /// <summary>
    /// Creates a factory with an optional fallback for application-specific dialogs.
    /// </summary>
    /// <param name="chain">The next factory in the chain.</param>
    public DialogFactory(IDialogFactory? chain = null) : base(chain)
    {
    }

    /// <summary>
    /// Forces right-to-left reading order for message boxes.
    /// </summary>
    public bool MessageBoxRightToLeft { get; set; }

    /// <inheritdoc />
    /// <remarks>Save and folder requests go to the next factory when there is one. Without one, this factory shows its own pickers.</remarks>
    public override async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings switch
        {
            MessageBoxSettings message => await ShowMessageBoxAsync(owner, message),
            // MAUI has an open file picker but no save or folder picker.
            // The save and folder pickers below are our own, so a chained factory takes priority over them.
#if WINDOWS
            OpenFileDialogSettings open => await FrameworkDialogsApi.ShowOpenFileDialogAsync(GetWindow(owner), open),
            SaveFileDialogSettings save when Chain == null => await FrameworkDialogsApi.ShowSaveFileDialogAsync(GetWindow(owner), save),
            OpenFolderDialogSettings folder when Chain == null => await FrameworkDialogsApi.ShowOpenFolderDialogAsync(GetWindow(owner), folder),
#else
            OpenFileDialogSettings open => await FrameworkDialogsApi.ShowOpenFileDialogAsync(open, GetFileTypes(open.Filters)),
#endif
#if ANDROID || IOS || MACCATALYST
            SaveFileDialogSettings save when Chain == null => await ShowNativeSavePickerAsync(owner, save),
            OpenFolderDialogSettings folder when Chain == null => await ShowOwnedDialogAsync(
                owner ?? GetMainPage(), (page, token) => NativeFolderPicker.ShowAsync(page, folder, token)),
#endif
            _ => await base.ShowDialogAsync(owner, settings)
        };

#if ANDROID || IOS || MACCATALYST
    // Uses the native picker for the owner's window and observes the owner's lifetime.
    private Task<IDialogStorageFile?> ShowNativeSavePickerAsync(IView? owner, SaveFileDialogSettings settings)
    {
        settings.SelectedFileType = null;
        var name = NativeSavePicker.GetSuggestedName(settings);
#if ANDROID
        var mimeType = GetFileType(System.IO.Path.GetExtension(name)).MimeType;
        return ShowOwnedDialogAsync(owner ?? GetMainPage(), (page, token) => NativeSavePicker.ShowAsync(page, settings, name, mimeType, token));
#else
        return ShowOwnedDialogAsync(owner ?? GetMainPage(), (page, token) => NativeSavePicker.ShowAsync(page, settings, name, token));
#endif
    }
#endif

#if !WINDOWS
    // Uses each platform's filter format when supplied, falling back to an unrestricted picker.
    private FilePickerFileType? GetFileTypes(IList<FileFilter> filters)
    {
        var platform = DeviceInfo.Platform;
        var extensions = filters.SelectMany(x => x.Extensions ?? []).ToArray();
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
        var page = FindNavigation(owner).Page;
        var direction = MessageBoxRightToLeft
            ? FlowDirection.RightToLeft
            : (owner is ViewNavigationWrapper entry ? entry.Ref : owner?.RefObj) is VisualElement { FlowDirection: not FlowDirection.MatchParent } view
                ? view.FlowDirection
                : page.FlowDirection;
        return FrameworkDialogsApi.ShowMessageBoxAsync(page, settings, direction);
    }

    /// <summary>
    /// Gets the dialog manager that uses this factory chain.
    /// </summary>
    /// <exception cref="InvalidOperationException">No MAUI dialog manager uses the chain.</exception>
    protected DialogManager Manager =>
        GetDialogManager() as DialogManager ?? throw new InvalidOperationException("A MAUI dialog manager is required.");

    /// <summary>
    /// Presents an add-on dialog on the owner's page with a cancellation signal for owner or window closure.
    /// </summary>
    /// <param name="owner">The owner of the dialog.</param>
    /// <param name="show">Shows the dialog on the owner's page and returns its result.</param>
    /// <typeparam name="TResult">The type of the dialog result.</typeparam>
    /// <returns>The dialog result.</returns>
    protected async Task<TResult> ShowOwnedDialogAsync<TResult>(IView owner, Func<Page, CancellationToken, Task<TResult>> show)
    {
        var navigation = FindNavigation(owner);
        using var lifetime = navigation.ObserveLifetime(owner);
        return await show(navigation.Page, lifetime.Token);
    }

    /// <summary>
    /// Locates the view for an add-on dialog model using the configured MAUI view locator.
    /// </summary>
    /// <param name="model">The dialog's view model.</param>
    /// <param name="owner">The owner of the dialog.</param>
    /// <returns>The located view.</returns>
    protected ViewDefinition LocateView(INotifyPropertyChanged model, IView owner) =>
        Manager.LocateView(model, owner.ViewModel);

    // Resolves the navigation of the dialog owner's window.
    private NavigationManager FindNavigation(IView? owner) => Manager.FindNavigation(owner);

    // The owner's window, which native pickers attach to.
    private Window GetWindow(IView? owner) =>
        FindNavigation(owner).Window ?? throw new InvalidOperationException("The owner's window is closed.");

    // The current page of the main window owns an ownerless dialog.
    private IView GetMainPage() => Manager.GetMainWindow() ?? throw new InvalidOperationException("The main window has no page.");
}
