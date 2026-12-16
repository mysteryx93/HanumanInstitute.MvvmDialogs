# Navigation

Avalonia, WinUI, Uno and MAUI support single-page navigation. You call show on ViewModels and the library handles navigation, animations and back history on its own, with the same syntax as a regular desktop app.

`Activate(model)` brings an already-open page to the top of the history with its opening animation. It returns `false` when the page is not open or owns a modal.

Calling `Show` again with a ViewModel that is already open moves its page to the top of the history. If that page is waiting on a dialog it opened with `ShowDialogAsync`, nothing moves and the dialog stays in front.

A multi-step wizard shown as a chain of modal pages can return to any earlier step by closing the step after it, or leave entirely by closing its first step.

You can add dialogs and popups to the Back chain through navigation's `CancellableActions.RunAsync`.

Load the destination’s data before showing it so the current page stays visible while it loads:

```csharp
var account = new AccountViewModel(session);
await account.LoadAsync(cancellationToken);
await dialogs.ShowAsync(this, account, NavigationAction.Replace, cancellationToken);
```

## Back

On mobile, back navigation is handled automatically and can be vetoed. You can create your own desktop layout with a back button. In WinUI and Uno, the Back key, Alt+Left and the mouse Back button also go back.

On desktop, each window or single-view root has its own page history. `GetNavigation(owner)` returns the history of the host that shows the owner, or `null` when the owner is not open in page navigation.

The history exposes `History` (the list of view models) and `CanGoBack`. Both notify change, so a view can bind to them. Call `GetNavigation` on the UI thread once the view is shown, for example from `IViewLoaded.OnLoaded`.

```csharp
public partial class EditorViewModel(IDialogService dialogs) : ObservableObject, IViewLoaded
{
    [ObservableProperty]
    public partial INavigationHistory? Navigation { get; private set; }

    public void OnLoaded() => Navigation = dialogs.GetNavigation(this);

    [RelayCommand]
    private Task BackAsync() => Navigation?.GoBackAsync() ?? Task.CompletedTask;
}
```

```xml
<Button Content="Back" Command="{Binding BackCommand}" IsEnabled="{Binding Navigation.CanGoBack}" />
```

`GoBackAsync()` dismisses the newest popup, or closes the current page and reveals the previous one. `GoBackAsync(target)` closes every page above the target in one transition (for example, return to a main menu). Closing models can veto through `IViewClosing`.

## NavigationAction

`Show` and `ShowAsync` use a `NavigationAction` that defaults to `Push` on most platforms, `Replace` on Godot. Set the default on `DialogManager.DefaultNavigationAction`.

- **Push**: Keep the current page in the back history.
- **Replace**: Remove the owner page from history, or the current page when the owner is not a page in that history. Open modal pages and their owners stay.
- **Reset**: Make the destination the only page in history and cancel pending modal results from retired pages.
- **NewWindow**: Open the destination in a new window whose history starts with it (desktop navigation only). MAUI supports it on Windows and Mac Catalyst.

Use Back or `Close` to let a ViewModel veto closing through `IViewClosing`. `Replace` and `Reset` remove pages directly.

With page navigation on desktop, each window has its own navigation. The first page shown without an owner opens the main window; later ownerless pages navigate in the main window, and a page shown with an owner navigates in the owner's window. `Show(owner, viewModel, NavigationAction.NewWindow)` opens another window whose history starts with that page. A single-view application has one navigation, and `NewWindow` throws `NotSupportedException`.

`DialogManager.OpensWindows` indicates whether the manager supports `NewWindow`. `DialogManager.Navigations` lists open navigation hosts in opening order.

## Custom layout

Use a layout to surround the pages with tabs, a flyout or a Back button. Place a `NavigationPresenter` in the layout where the pages should appear. The layout receives its host's `NavigationManager` as its data context. A Back button can bind to `CanGoBack` and call `GoBackAsync()`. [Register the layout](viewlocator.md#navigation-views) with `RegisterNavigationLayout<TLayout>()`. [MAUI sample](../samples/Maui/Gallery/Views/NavigationManagerView.cs)

To present pages yourself, implement `INavigationTransition` on the layout and display the manager's `CurrentView`.

To choose a layout or window separately for each navigation, override `CreateNavigationView` or `CreateNavigationWindow` on the platform's `DialogManager`.

## View cache

In navigation mode, views are cached after navigating away. History keeps the view model; the view can be recreated from it.

- **NoCache**: Releases the view and recreates it on return.
- **WeakCache**: Reuses the view if it has not been garbage collected.
- **StrongCache**: Keeps the view until the page leaves history.

The default is `WeakCache` on most platforms and `NoCache` on Godot. Set the default on `DialogManager.DefaultViewCacheMode`.

To override it for one view, set `PageNavigation.ViewCacheMode` in XAML.

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:nav="using:HanumanInstitute.MvvmDialogs.Avalonia.Navigation"
             nav:PageNavigation.ViewCacheMode="StrongCache" />
```

## Transitions

Set the app-wide animation on the platform `DialogManager` you pass to `DialogService`.

```csharp
var manager = new DialogManager
{
    DefaultPageTransition = new Avalonia.Animation.PageSlide(TimeSpan.FromMilliseconds(180)),
    DefaultViewCacheMode = NavigationViewCacheMode.WeakCache,
    DefaultNavigationAction = NavigationAction.Push
};
```

On desktop, each navigation window has its own `NavigationManager`. To change one window's default animation, call `GetNavigation` on your `IDialogService` with a view model already open in that window.

```csharp
(dialogService.GetNavigation(openViewModel) as NavigationManager)?.PageTransition = 
    new Avalonia.Animation.CrossFade(TimeSpan.FromMilliseconds(180));
```

To override the window's animation for one page, set `PageNavigation.Transition` in XAML. A page without an override uses its host's current default.

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:nav="using:HanumanInstitute.MvvmDialogs.Avalonia.Navigation">
    <nav:PageNavigation.Transition>
        <CrossFade Duration="0:0:0.25" />
    </nav:PageNavigation.Transition>
</UserControl>
```

Set a window's `PageTransition` to `null` to use `DialogManager.DefaultPageTransition` again.

To skip animation, use `NullTransition.Instance` in code, or `<nav:NullTransition />` in XAML.

`Show` starts presentation and `ShowAsync` waits for the opening transition. With an animation configured, modal pages animate when they open and close. A page change requested during a transition waits for it to finish. Back requests during a transition leave page history unchanged.

Each page remembers its declared transition even after its view is released. When several pages close together, the transition for the oldest closing page plays once in reverse.

### PageTransition

In Avalonia, use any `IPageTransition`, such as `PageSlide` or `CrossFade`. For WinUI, Uno and MAUI, the library provides `PageTransition`, which fades the pages, slides them, or both.

```csharp
var manager = new DialogManager
{
    DefaultPageTransition = new PageTransition { Duration = 200, SlideDistance = 48 }
};
```

uint **Duration**: The length of the animation in milliseconds. Defaults to `200`.

bool **Fade**: Fades the old page out while the new page fades in. Defaults to `true`.

double **SlideDistance**: How far the pages slide horizontally, in device-independent units. They move left going forward and right going back. Defaults to `0`, which disables sliding.

For a different animation, implement `INavigationPageTransition<FrameworkElement>` in WinUI and Uno, or `INavigationPageTransition<VisualElement>` in MAUI.
