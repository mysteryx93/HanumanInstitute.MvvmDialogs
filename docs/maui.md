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

## CollectionView on Windows

In .NET MAUI 11, the `CollectionView` control can show only the first row until you move the pointer over the list. In single-selection mode, it can also [leave the initial row highlighted](https://github.com/dotnet/maui/issues/41610) after you select another row, even though `SelectedItem` is correct.

If you see either symptom, add this setting to a `PropertyGroup` in your app's `.csproj` to use the previous Windows handler.

```xml
<UseWindowsCollectionView2Handler>false</UseWindowsCollectionView2Handler>
```

If filtering or sorting still leaves extra rows highlighted, remove the custom `Selected` visual state from the item template and let Windows draw the selection. A recycled row can retain the previous item's highlight.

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
