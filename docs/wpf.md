# MVVM Framework for WPF

Add a reference to `HanumanInstitute.MvvmDialogs.Wpf`.

In `App.xaml.cs`, register the service and view models with your Dependency Injection container. Pass the provider's resolver as `viewModelFactory` so `CreateViewModel<T>()` resolves constructor dependencies. Open the main window through the dialog service so its view model receives lifecycle events. Remove the window's `StartupUri` from `App.xaml` to avoid opening it twice.

```csharp
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Ioc.Default.ConfigureServices(new ServiceCollection()
            .AddSingleton<IDialogService>(services => new DialogService(
                viewModelFactory: services.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<AddNameViewModel>()
            .BuildServiceProvider());

        var dialogService = Ioc.Default.GetRequiredService<IDialogService>();
        dialogService.Show(null, dialogService.CreateViewModel<MainViewModel>());
    }
}
```

[ViewLocator](viewlocator.md): Map ViewModels to windows and navigation controls.

[ViewModels](viewmodels.md): Modal results, lifecycle events, and close vetoes.

[CollectionView](collectionview.md): Selection and document workspaces for `ListBox` and `TabControl`.

[Data templates](templates.md): Render embedded views with `Application.Resources`.

[Dialog service](dialogs.md): Child windows, dialogs, pickers, and message boxes.

[Testing and logging](testing.md): ViewModel tests, logging, and threading.

## Synchronous calls

WPF provides synchronous `ShowDialog` in the `HanumanInstitute.MvvmDialogs.Wpf` namespace on top of the standard async methods.

```csharp
var child = dialogService.CreateViewModel<AddNameViewModel>();
return dialogService.ShowDialog(this, child);
```

Call synchronous `ShowDialog` and synchronous pickers on the UI thread.

To handle synchronous framework dialogs in a custom factory, derive from `DialogFactorySyncBase` or the WPF `DialogFactory` and override `ShowDialog`.

## Picker options

To select multiple folders, call `ShowOpenFoldersDialogAsync` with `AllowMultiple = true`. WPF also provides synchronous picker calls such as `ShowOpenFileDialog`.

Pass `WpfOpenFileDialogSettings` or `WpfSaveFileDialogSettings` for Windows-specific options. Both expose `AddExtension`, `CheckFileExists`, `CheckPathExists`, and `CustomPlaces`. With `ShowReadOnly` enabled, read `ReadOnlyChecked` after acceptance.

```csharp
var settings = new WpfSaveFileDialogSettings { CreatePrompt = true, DefaultExtension = "txt" };
settings.CustomPlaces.Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
using var file = await dialogs.ShowSaveFileDialogAsync(this, settings);
```

## Message boxes

WPF uses the native Windows message box. Call `ShowMessageBoxAsync` or the synchronous `ShowMessageBox`.

You can set app-wide settings on `DialogFactory`.

bool **MessageBoxRightToLeft**: Enables right-to-left reading order.

bool **MessageBoxDefaultDesktopOnly**: Shows the notification on the default desktop of the interactive window station.

bool **MessageBoxServiceNotification**: Shows the notification on the active desktop, including when no user is logged on.

```csharp
services.AddSingleton<IDialogService>(provider => new DialogService(
    dialogManager: new DialogManager(
        dialogFactory: new DialogFactory { MessageBoxRightToLeft = true }),
    viewModelFactory: provider.GetService));
```

Windows requires an ownerless message box for the two service notification flags. Use `ShowMessageBox(null, "msg")` for these 2 options. If owner is set, it will show a regular message box.

## Demos

[Quickstart](../samples/Wpf/Quickstart): Simple input dialog (CommunityToolkit.Mvvm, StrongViewLocator).

[Gallery](../samples/Wpf/Gallery): Dialogs, close confirmation, prompts, and pickers (ReactiveUI, GeneratedViewLocator).

[Ookii folder picker](../samples/Wpf/OokiiFolderPicker): Custom factory & picker. (CommunityToolkit.Mvvm, ViewLocatorBase)

[Workspace](../samples/Wpf/Workspace): Document tabs and tool panels with WorkspaceCollectionView. (ReactiveUI, StrongViewLocator)

[PhotoCraft](../samples/Wpf/PhotoCraft): Control PhotoCraft canvases through a custom IView. (ReactiveUI, GeneratedViewLocator)
