# MVVM Framework for WinUI

Add a reference to `HanumanInstitute.MvvmDialogs.WinUI`.

In `App.xaml.cs`, register the service and view models with your Dependency Injection container. Pass the provider's resolver as `viewModelFactory` so `CreateViewModel<T>()` resolves constructor dependencies. Open the main window through the dialog service so its view model receives lifecycle events.

```csharp
public partial class App : Application
{
    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var locator = new StrongViewLocator();
        locator.Register<MainViewModel, MainView>();
        locator.Register<AddNameViewModel, AddNameView>();
        locator.RegisterNavigationWindow(() => new Window { Title = "My app" });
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

[ViewLocator](viewlocator.md): Map ViewModels to views.

[ViewModels](viewmodels.md): Modal results, lifecycle events, and close vetoes.

[Dialog service](dialogs.md): Child windows, dialogs, pickers, and message boxes.

[Navigation](navigation.md): Single-page navigation, Back history, and page transitions.

[CollectionView](collectionview.md): Lists with selection, sorting and document tabs.

[Data templates](templates.md): Render embedded views with `Application.Resources`.

[Testing and logging](testing.md): ViewModel tests, logging, and threading.

## Window appearance

To set the desktop startup size, call `AppWindow.Resize` on the window from your factory. The dimensions are in physical pixels. To size in scaled pixels, see the samples' [WindowSize.cs](../samples/WinUI/Controls/WindowSize.cs).

```csharp
locator.RegisterNavigationWindow(() =>
{
    var window = new Window { Title = "My app" };
    window.AppWindow.Resize(new(1100, 700));
    return window;
});
```

## Navigation animations

Set an `INavigationPageTransition<FrameworkElement>` as the default at startup, or set `PageNavigation.Transition` on a view to give it its own animation. [PageTransition options](navigation.md#pagetransition)

```csharp
var manager = new DialogManager(viewLocator: locator)
{
    DefaultPageTransition = new PageTransition { Duration = 200, SlideDistance = 48 }
};
```

```xml
<UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:md="using:HanumanInstitute.MvvmDialogs.WinUI"
             xmlns:nav="using:HanumanInstitute.MvvmDialogs.WinUI.Navigation"
             x:Class="MyApp.Views.SettingsView">
    <nav:PageNavigation.Transition>
        <md:PageTransition Duration="300" />
    </nav:PageNavigation.Transition>
</UserControl>
```

## Data templates

Define the locator in `App.xaml` to display embedded ViewModels with their views. [How it works](templates.md#template-selectors)

```xml
<Application xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:md="using:HanumanInstitute.MvvmDialogs.WinUI">
    <Application.Resources>
        <ResourceDictionary>
            <!-- Your ViewLocator goes here -->
            <md:ViewLocatorBase x:Key="ViewLocator" />
            <md:ViewLocatorTemplateSelector x:Key="ViewTemplates" ViewLocator="{StaticResource ViewLocator}">
                <md:ViewLocatorTemplateSelector.Template>
                    <DataTemplate>
                        <md:ViewLocatorPresenter ViewLocator="{StaticResource ViewLocator}" />
                    </DataTemplate>
                </md:ViewLocatorTemplateSelector.Template>
            </md:ViewLocatorTemplateSelector>
            <Style TargetType="ContentControl">
                <Setter Property="ContentTemplateSelector" Value="{StaticResource ViewTemplates}" />
            </Style>
            <Style TargetType="ListView">
                <Setter Property="ItemTemplateSelector" Value="{StaticResource ViewTemplates}" />
            </Style>
            <Style TargetType="GridView">
                <Setter Property="ItemTemplateSelector" Value="{StaticResource ViewTemplates}" />
            </Style>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

Get the same locator in your app startup and pass it to `DialogManager`.

```csharp
var locator = Application.Current.Resources.TryGetValue("ViewLocator", out var resource) ? (ViewLocatorBase)resource : new();
```

## Message boxes

Message boxes use `ContentDialog` and share one popup slot per UI dispatcher.

`DialogFactory.MessageBoxRightToLeft` forces right-to-left reading order.

## Demos

[Quickstart](../samples/WinUI/Quickstart): Simple input dialog (CommunityToolkit.Mvvm, StrongViewLocator).

[Gallery](../samples/WinUI/Gallery): Dialogs, close confirmation, prompts, and pickers (ReactiveUI, GeneratedViewLocator).

[Workspace](../samples/WinUI/Workspace): Document tabs and tool panels with WorkspaceCollectionView (ReactiveUI, StrongViewLocator).

[PhotoCraft](../samples/WinUI/PhotoCraft): Control PhotoCraft canvases through a custom IView (ReactiveUI, GeneratedViewLocator).
