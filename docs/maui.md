# MVVM Framework for MAUI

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

Remove the template's `App.CreateWindow` override if present, and leave `Application.MainPage` unset. At startup, `DialogWindowCreator` has the `DialogManager` create the first window, so `MainViewModel` receives its lifecycle events.

[ViewLocator](viewlocator.md): Map ViewModels to views.

[ViewModels](viewmodels.md): Modal results, lifecycle events, and close vetoes.

[Dialog service](dialogs.md): Child windows, dialogs, pickers, and message boxes.

[Navigation](navigation.md): Single-page navigation, Back history, and page transitions.

[CollectionView](collectionview.md): Lists with selection, sorting and document tabs.

[Data templates](templates.md): Render embedded views with `Application.Resources`.

[Testing and logging](testing.md): ViewModel tests, logging, and threading.

## Window appearance

The manager creates a `Window` for each navigation window and sets its binding context to that window's `NavigationManager`. Style the default window with the `navigation-window` class.

```xml
<Style TargetType="Window" Class="navigation-window">
    <Setter Property="Title" Value="My app" />
    <Setter Property="Width" Value="1100" />
    <Setter Property="Height" Value="700" />
</Style>
```

You can also create the window yourself:

```csharp
locator.RegisterNavigationWindow(() => new Window { Title = "My app", Width = 1100, Height = 700 });
```

## Navigation animations

Set an `INavigationPageTransition<VisualElement>` as the default at startup, or set `PageNavigation.Transition` on a view to give it its own animation. [PageTransition options](navigation.md#pagetransition)

```csharp
var manager = new DialogManager(viewLocator: locator)
{
    DefaultPageTransition = new PageTransition { Duration = 200, SlideDistance = 48 }
};
```

```xml
<ContentView xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:md="clr-namespace:HanumanInstitute.MvvmDialogs.Maui;assembly=HanumanInstitute.MvvmDialogs.Maui"
             xmlns:nav="clr-namespace:HanumanInstitute.MvvmDialogs.Maui.Navigation;assembly=HanumanInstitute.MvvmDialogs.Maui"
             x:Class="MyApp.Views.SettingsView">
    <nav:PageNavigation.Transition>
        <md:PageTransition Duration="300" />
    </nav:PageNavigation.Transition>
</ContentView>
```

## Data templates

Define the locator in `App.xaml` to display embedded ViewModels with their views. [How it works](templates.md#template-selectors)

```xml
<Application xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:md="clr-namespace:HanumanInstitute.MvvmDialogs.Maui;assembly=HanumanInstitute.MvvmDialogs.Maui">
    <Application.Resources>
        <!-- Your ViewLocator goes here -->
        <md:ViewLocatorBase x:Key="ViewLocator" />
        <md:ViewLocatorTemplateSelector x:Key="ViewTemplates" ViewLocator="{StaticResource ViewLocator}" />
        <Style TargetType="CollectionView">
            <Setter Property="ItemTemplate" Value="{StaticResource ViewTemplates}" />
        </Style>
    </Application.Resources>
</Application>
```

Get the same locator in your app startup and pass it to `DialogManager`.

```csharp
var locator = Application.Current!.Resources.TryGetValue("ViewLocator", out var resource) ? (ViewLocatorBase)resource : new();
```

> [!NOTE]
> In MAUI 11, `CollectionView` has two bugs on Windows:
>
> - Only the first row shows until you move the pointer over the list.
> - The row selected at startup stays highlighted after you select another one. This is [MAUI issue #41610](https://github.com/dotnet/maui/issues/41610), fixed after version 11.0.20.
>
> If you run into either one, switch back to the previous `CollectionView` handler by adding this to a `PropertyGroup` in your `.csproj`:
>
> ```xml
> <UseWindowsCollectionView2Handler>false</UseWindowsCollectionView2Handler>
> ```
>
> If filtering or sorting still leaves extra rows highlighted, remove the custom `Selected` visual state from the item template.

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

[Quickstart](../samples/Maui/Quickstart): Simple input dialog (CommunityToolkit.Mvvm, StrongViewLocator).

[Gallery](../samples/Maui/Gallery): Dialogs, close confirmation, prompts, and pickers (ReactiveUI, GeneratedViewLocator).

When building the Gallery from source on Android, iOS, or Mac Catalyst, pass `-p:BuildMauiNativePickers=true` to build the native save and folder pickers.

[Workspace](../samples/Maui/Workspace): Document tabs and tool panels with WorkspaceCollectionView (ReactiveUI, StrongViewLocator).

[PhotoCraft](../samples/Maui/PhotoCraft): Control PhotoCraft canvases through a custom IView (ReactiveUI, GeneratedViewLocator).
