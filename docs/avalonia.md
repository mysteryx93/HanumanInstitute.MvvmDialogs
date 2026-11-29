# MVVM Framework for Avalonia

Add references to `HanumanInstitute.MvvmDialogs.Avalonia` and `HanumanInstitute.MvvmDialogs.Avalonia.MessageBox` for the setup below.

In `App.xaml.cs`, register the service and view models with your Dependency Injection container. Pass the provider's resolver as `viewModelFactory` so `CreateViewModel<T>()` resolves constructor dependencies. Open the main window through the dialog service so its view model receives lifecycle events.

```csharp
using HanumanInstitute.MvvmDialogs.Avalonia.MessageBox;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode)
        {
            Ioc.Default.ConfigureServices(new ServiceCollection()
                .AddSingleton<IDialogService>(services => new DialogService(
                    new DialogManager(dialogFactory: new DialogFactory().AddMessageBox(MessageBoxMode.Popup)),
                    viewModelFactory: services.GetService))
                .AddTransient<MainViewModel>()
                .AddTransient<AddNameViewModel>()
                .BuildServiceProvider());

            var dialogService = Ioc.Default.GetRequiredService<IDialogService>();
            dialogService.Show(null, dialogService.CreateViewModel<MainViewModel>());
        }
        base.OnFrameworkInitializationCompleted();
    }
}
```

With ReactiveUI and Splat, pass the Splat resolver’s `GetService` method as `viewModelFactory`. See the [Gallery’s Splat registration](../samples/Avalonia/Gallery/Gallery/Composition.cs#L49).

[ViewLocator](viewlocator.md): Map ViewModels to windows and navigation controls.

[ViewModels](viewmodels.md): Modal results, lifecycle events, and close vetoes.

[CollectionView](collectionview.md): Selection and document workspaces for `ListBox` and `TabControl`.

[Data templates](templates.md): Render embedded views with `Application.DataTemplates`.

[Dialog service](dialogs.md): Child windows, dialogs, pickers, and message boxes.

[Testing and logging](testing.md): ViewModel tests, logging, and threading.

## ViewLocator with navigation

Desktop opens a `Window`. Mobile and browser use `ISingleViewApplicationLifetime` to navigate between `UserControl` views. To share a layout and `MainViewModel`, host `<views:MainView />` inside `MainWindow`.

Register the navigation view and desktop window. To use page navigation on desktop, set `ForceSinglePageNavigation` before registration. Read `IViewLocatorNavigation.UseSinglePageNavigation` for the active mode.

```csharp
var locator = new StrongViewLocator { ForceSinglePageNavigation = true };
locator.Register<MainViewModel, MainView, MainWindow>();
locator.Register<EntryViewModel, EntryView, EntryWindow>();
var manager = new DialogManager(viewLocator: locator);
```

In single-page mode, `Show(owner, child)` pushes a page. `ShowDialogAsync(owner, child)` awaits its result. Keep the full view state in the ViewModel because navigation can expire and recreate the views.

Calling Show again with the same open ViewModel instance moves its page to the end of the history. If the page owns an open modal, the modal stays in front and the owner keeps its position. `ShowDialogAsync` throws `InvalidOperationException` if the same ViewModel instance is already open.

Back requests closure of the active popup or the current page. Page closure honors `IViewClosing`. The platform handles Back at the root. A custom Back button uses `manager.NavigationManager.CanGoBack` and `GoBackAsync()`.

For custom overlays, use `owner.RunOverlayAsync` when you need the owner’s `TopLevel`, or `owner.WithOverlaySurfaceAsync` for a temporary `ContentControl`. Both handle Back and dismiss the overlay when its owner leaves.

## Message boxes

Avalonia has no built-in message box API. Register a MessageBox provider on the manager’s `DialogFactory`.

### HanumanInstitute.MvvmDialogs.Avalonia.MessageBox

Uses [MessageBox.Avalonia](https://github.com/AvaloniaCommunity/MessageBox.Avalonia). Register with 
`IDialogFactory.AddMessageBox(MessageBoxMode.Popup)` or `MessageBoxMode.Window` (desktop-only).

### HanumanInstitute.MvvmDialogs.Avalonia.Fluent

Uses  [FluentAvalonia](https://github.com/amwx/FluentAvalonia). Register with
`IDialogFactory.AddFluent(FluentMessageBoxType.ContentDialog)` or `FluentMessageBoxType.TaskDialog` to route the message box calls. It also adds the following methods on `IDialogService`.

FAContentDialogResult **ShowContentDialogAsync(owner, ContentDialogSettings?)**: Sets button labels and the default action through `ContentDialogSettings`. The result identifies the primary or secondary button, or is `None` on dismissal.

FATaskDialogStandardResult **ShowTaskDialogAsync(owner, TaskDialogSettings?)**: Supports buttons, commands, a footer, and a progress bar through `TaskDialogSettings`. It returns `None` when the dialog produces no standard result.

### HanumanInstitute.MvvmDialogs.Avalonia.DialogHost

Uses [DialogHost.Avalonia](https://github.com/AvaloniaUtils/DialogHost.Avalonia). Register with `IDialogFactory.AddDialogHost()`. It adds the following method.

object? **ShowDialogHostAsync(owner, DialogHostSettings)**: Opens a dialog and returns the value supplied when the dialog closes, or `null` if no value is supplied.

#### DialogHostSettings

object? **Content**: Required. A ViewModel, a control, or other content to display.

bool **CloseOnClickAway**: Allows dismissal by clicking outside the popup. Defaults to `false`.

object? **CloseOnClickAwayParameter**: The result returned when the popup is dismissed by clicking outside it.

IDialogPopupPositioner? **PopupPositioner**: Controls where the popup appears.

IBrush? **OverlayBackground**: The background brush behind the popup.

Thickness? **DialogMargin**: The margin around the popup.

bool **DisableOpeningAnimation**: Disables the opening animation. Defaults to `true`.

DialogClosingEventHandler? **ClosingHandler**: Replaces the ViewModel’s close veto. Call `e.Cancel()` to keep the dialog open.

```csharp
var result = await dialogs.ShowDialogHostAsync(owner, new DialogHostSettings
{
    Content = popupViewModel,
    CloseOnClickAway = true,
    CloseOnClickAwayParameter = "Dismissed"
});
```

## Storage and bookmarks

Get the owner’s Avalonia storage provider with `dialogs.GetTopLevel(owner)?.StorageProvider`. Use `ToDialog()` to wrap native files or folders for the shared API.

```csharp
var storage = dialogs.GetTopLevel(owner)!.StorageProvider;
using var documents = (await storage.TryGetWellKnownFolderAsync(WellKnownFolder.Documents))?.ToDialog();

using var file = await dialogs.ShowOpenFileDialogAsync(owner, new OpenFileDialogSettings
{
    SuggestedStartLocation = documents
});
```

On WebAssembly, disposing the write stream commits the save. Use `await using` to await completion.

For persistent access, check `AvaloniaDialogStorageItem.CanBookmark` and store the token from `SaveBookmarkAsync()` if it returns one. Reopen it through the provider with `OpenFileBookmarkAsync` or `OpenFolderBookmarkAsync`. Call `ReleaseBookmarkAsync()` when access is no longer needed.

[Shared picker and storage API](dialogs.md#framework-dialogs)

## Demos

[Quickstart](../samples/Avalonia/Quickstart): Simple input dialog (CommunityToolkit.Mvvm, StrongViewLocator).

[Gallery](../samples/Avalonia/Gallery/Gallery.slnx): Dialogs, close confirmation, prompts, and pickers (ReactiveUI, GeneratedViewLocator).

[Ookii folder picker](../samples/Avalonia/OokiiFolderPicker): Custom factory & picker (CommunityToolkit.Mvvm, ViewLocatorBase).

[Workspace](../samples/Avalonia/Workspace/Workspace.slnx): Document tabs and tool panels with WorkspaceCollectionView (ReactiveUI, StrongViewLocator).

[PhotoCraft](../samples/Avalonia/PhotoCraft): Control PhotoCraft canvases through a custom IView (ReactiveUI, GeneratedViewLocator).
