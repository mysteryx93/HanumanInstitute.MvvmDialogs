# MVVM Framework for Uno Platform

Add a reference to `HanumanInstitute.MvvmDialogs.Uno` for Uno Desktop, Android, iOS, and WebAssembly. Use `HanumanInstitute.MvvmDialogs.WinUI` for the Windows App SDK target. [Gallery project references](../samples/Uno/Gallery/Gallery.csproj)

In `App.xaml.cs`, register the service and view models with your Dependency Injection container. Pass the provider's resolver as `viewModelFactory` so `CreateViewModel<T>()` resolves constructor dependencies. Open the main window through the dialog service so its view model receives lifecycle events.

```csharp
public partial class App : Application
{
    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var locator = new StrongViewLocator();
        locator.RegisterWindow<MainViewModel, MainWindow>();
        locator.Register<AddNameViewModel, AddNameView>();
        var manager = new DialogManager(viewLocator: locator);

        Ioc.Default.ConfigureServices(new ServiceCollection()
            .AddSingleton<IDialogService>(services => new DialogService(
                manager, viewModelFactory: services.GetService))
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

[Data templates](templates.md): Render embedded views with `Application.DataTemplates`.

[Dialog service](dialogs.md): Child windows, dialogs, pickers, and message boxes.

[Testing and logging](testing.md): ViewModel tests, logging, and threading.

Uno inherits WinUI so also read [WinUI section](winui.md).

## Pickers and browser downloads

The Windows App SDK target uses WinUI's pickers.

`DialogFactory.RegisterFileTypes` applies to all Uno pickers in the process. Use `UnoDialogStorageFile.Source` or `UnoDialogStorageFolder.Source` to access the underlying storage item.

On WebAssembly, `ShowSaveFileDialogAsync` gives your app a file to write. If the browser supports direct file access, the user chooses where to save before your app writes. Otherwise, the browser starts a download when your app calls `CompleteUpdatesAsync`.

Use the same code in both cases. Here `file` is the `UnoDialogStorageFile` returned by the save dialog.

```csharp
CachedFileManager.DeferUpdates(file.Source);
await using (var stream = await file.OpenWriteAsync())
{
    await stream.WriteAsync("Hello, world!"u8.ToArray());
}
await CachedFileManager.CompleteUpdatesAsync(file.Source);
```

## Demos

[Quickstart](../samples/Uno/Quickstart): Simple input dialog (CommunityToolkit.Mvvm, StrongViewLocator).

[Gallery](../samples/Uno/Gallery): Dialogs, close confirmation, prompts, and pickers (ReactiveUI, GeneratedViewLocator).

[Workspace](../samples/Uno/Workspace): Document tabs and tool panels with WorkspaceCollectionView (ReactiveUI, StrongViewLocator).

[PhotoCraft](../samples/Uno/PhotoCraft): Control PhotoCraft canvases through a custom IView (ReactiveUI, GeneratedViewLocator).
