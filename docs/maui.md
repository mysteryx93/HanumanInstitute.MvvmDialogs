# MVVM Framework for .NET MAUI

Add a reference to `HanumanInstitute.MvvmDialogs.Maui`.

In `MauiProgram.cs`, register the dialog service, ViewModels, and a window creator for the root ViewModel. Pass the provider's resolver as `viewModelFactory` so `CreateViewModel<T>()` resolves constructor dependencies.

```csharp
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>();
        var locator = new StrongViewLocator();
        locator.Register<MainViewModel, MainView>();
        locator.Register<AddNameViewModel, AddNameView>();
        builder.Services
            .AddSingleton<IDialogService>(services => new DialogService(
                new DialogManager(viewLocator: locator), viewModelFactory: services.GetService))
            .AddSingleton<IWindowCreator, DialogWindowCreator<MainViewModel>>()
            .AddTransient<MainViewModel>()
            .AddTransient<AddNameViewModel>();
        return builder.Build();
    }
}
```

**Default startup.** With the registration above, remove the template’s `App.CreateWindow` override if present and leave `Application.MainPage` unset. MAUI calls the registered `IWindowCreator`, which resolves `MainViewModel` and returns its mapped window.

**Custom startup.** If your app needs to configure the window before MAUI opens it, remove `IWindowCreator` registration and add `App.CreateWindow` override. Create the managed window with `DialogManager.CreateWindow(viewModel)`, configure it, and return it to MAUI.

[ViewLocator](viewlocator.md): Map ViewModels to windows and navigation controls.

[ViewModels](viewmodels.md): Modal results, lifecycle events, and close vetoes.

[CollectionView](collectionview.md): Selection and document workspaces for `ListBox` and `TabControl`.

[Data templates](templates.md): Render embedded views with `Application.DataTemplates`.

[Dialog service](dialogs.md): Child windows, dialogs, pickers, and message boxes.

[Testing and logging](testing.md): ViewModel tests, logging, and threading.

MAUI inherits WinUI so also read [WinUI section](winui.md).

## Framework dialogs

Windows uses Windows App SDK pickers. Android, iOS, and Mac Catalyst use MAUI's picker to open files.

MAUI provides no save picker for non-Windows platforms and MAUI Toolkit's implementation is not compatible for this library, so we had to implement it ourselves (similar to Avalonia).

Sandboxed Mac Catalyst apps need the `com.apple.security.files.user-selected.read-write` entitlement.

## Message boxes

MAUI uses a native alert for `Ok` and `OkCancel`, and an action sheet for `YesNo` and `YesNoCancel`.

`DialogFactory.MessageBoxRightToLeft` forces right-to-left reading order.

## MAUI Toolkit popups

Add a reference to `HanumanInstitute.MvvmDialogs.Maui.Toolkit`. Register with `IDialogFactory.AddToolkit()`. It adds the following method to `IDialogService`.

bool? **ShowPopupAsync(owner, viewModel, IPopupOptions?)**: Opens a dialog in a Toolkit popup. Map the popup ViewModel to a MAUI `View`, such as `ContentView`. Tap-away dismissal returns null.

## Demos

[Quickstart](../samples/Maui/Quickstart): Simple input dialog (CommunityToolkit.Mvvm, GeneratedViewLocator).

[Gallery](../samples/Maui/Gallery): Dialogs, close confirmation, prompts, and pickers (ReactiveUI, GeneratedViewLocator).

When building the Gallery from source on Android, iOS, or Mac Catalyst, pass `-p:BuildMauiNativePickers=true` to build the native save and folder pickers.

[Workspace](../samples/Maui/Workspace): Document tabs and tool panels with WorkspaceCollectionView (ReactiveUI, StrongViewLocator).

[PhotoCraft](../samples/Maui/PhotoCraft): Control PhotoCraft canvases through a custom IView (ReactiveUI, GeneratedViewLocator).
