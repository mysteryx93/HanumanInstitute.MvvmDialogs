# MVVM Framework for WinUI 3

Add a reference to `HanumanInstitute.MvvmDialogs.WinUI`.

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

## Windows and navigation

WinUI does not support childs or dialogs, but it supports multiple windows. If viewModel maps to a Window, `Show(null, viewModel)` opens a new window with its own navigation history.

Within a window, `Show(owner, viewModel)` navigates to a page or user control. `ShowDialogAsync(owner, viewModel)` waits for a result from a page or `ContentDialog` popup. `manager.GoBackAsync(owner)` requests closure of the active popup or page.

For a window your app creates, set the root `FrameworkElement.DataContext` to a view model. On the UI thread, call manager.RegisterWindow(window), then window.Activate().

## Message boxes

Message boxes use `ContentDialog` and share one popup slot per UI dispatcher.

`DialogFactory.MessageBoxRightToLeft` forces right-to-left reading order.

## Demos

[Quickstart](../samples/WinUI/Quickstart): Simple input dialog (CommunityToolkit.Mvvm, StrongViewLocator).

[Gallery](../samples/WinUI/Gallery): Dialogs, close confirmation, prompts, and pickers (CommunityToolkit.Mvvm, GeneratedViewLocator).

[Workspace](../samples/WinUI/Workspace): Document tabs and tool panels with WorkspaceCollectionView (ReactiveUI, StrongViewLocator).

[PhotoCraft](../samples/WinUI/PhotoCraft): Control PhotoCraft canvases through a custom IView (ReactiveUI, GeneratedViewLocator).