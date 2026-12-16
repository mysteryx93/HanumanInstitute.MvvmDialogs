# Change Log

## 3.0-preview2 - 2026-12-16

### What's new

- Navigation now belongs to the shared library.
- Added navigation animations support, forward and backwards.
- Added `ShowAsync`. Completes when the page transition finishes.
- Added `NavigationAction` option to `Show` and `ShowAsync`: Push, Replace, Reset, NewWindow.
- Added `GoBackAsync(target)` to jump to a previous page. 
- Redesigned customization of navigation layouts and/or windows.
- View caching now supports: WeakCache, StrongCache, NoCache. Each view can set a different mode. ViewModel remains in history regardless of cache mode.
- Collection views can track existing observable collections.
- Support multiple navigation windows in Desktop Navigation mode, open with `NavigationAction.NewWindow`. Use `GetNavigation(owner)` to get the `NavigationManager`.
- Rewrote logging.
- Rewrote the test suite.
- Updated `mvvm-dialogs` skill for agents.

### Breaking changes

- Uno apps now use the `HanumanInstitute.MvvmDialogs.WinUI` package and namespace on every target. Use .NET 10 for Mono targets such as Uno WebAssembly.
- Use `NavigationManager` instead of `NavigationRoot` for navigation window. On Avalonia and MAUI, set `navigation-window` style class for window defaults.
- View locator now appends `View` or `Window` to names without a `ViewModel` suffix.
- Custom dialog factories use the core `DialogFactoryBase` or WPF's `DialogFactorySyncBase`. In WPF, change the owner parameter from `ViewWrapper?` to `IView?`.
- Removed Show<T>, ShowDialogAsync<T> and WPF's ShowDialog<T>. Use their non-generic equivalents.
- `IView.Activate()` now returns bool to indicate success.
- Replaced `UiExtensions.RunUiAsync` on Avalonia/WPF with `DialogManager.DispatchAsync` on all platforms.

## 3.0-preview1 - 2026-11-29

This is a major release and complete rewrite that solves many edge cases

- Added support for WinUI, Uno and MAUI with MAUI Toolkit.
- Added ViewLocatorGenerator.
- Completely rewrote the single-page navigation engine and back handling.
- Added CloseCoordinator to allow childs to veto (save confirmation) before closing the parent.
- Added view templates support and documentation.
- Added CollectionView, SortedCollectionView and WorkspaceCollectionView.
- Rewrote all the demos, including Workspace with document tabs and dock panels, and PhotoCraft that controls an external app via custom IView.
- Rewrote the documentation.
- .NET 11 desktop builds use runtime async.

### Breaking changes

#### Targets and packages

- Packages that targeted .NET 8 now target .NET 10 and .NET 11. Core and WPF still target .NET Framework 4.6.2.
- Avalonia packages are now strong-name signed and use Avalonia 12.2.0.

#### Storage and filters

- File filters now follow Uno’s extension-based design. [Built-in extension mappings for Avalonia](src/MvvmDialogs.Avalonia/DialogFactory.FileTypes.cs#L32)
- Replace `FileFilter.MimeTypes` and `FileFilter.AppleUniformTypeIdentifiers` with `FileFilter.Extensions`.
- Register custom MIME types and Apple type identifiers at startup with Avalonia’s `DialogFactory.RegisterFileTypes()`.
- `AvaloniaDialogStorageItem.MoveAsync` returns `null` for desktop or custom folder wrappers. Resolve a path-based destination through the intended Avalonia storage provider and wrap it with `ToDialog()`.
- Avalonia bookmark operations moved from `IDialogStorageItem` to `AvaloniaDialogStorageItem`.
- Custom `IDialogStorageFolder` implementations and test doubles must add `GetFileAsync(string name)`.
- Add `GetFolderAsync(string name)` to those implementations too. Both methods return `null` for missing items.
- `IDialogStorageFile.OpenWriteAsync()` now replaces existing file contents. For in-place desktop edits, use `LocalPath` with `System.IO`.
- `IDialogStorageItem.LocalPath` is now nullable. Check for `null` before using a filesystem API. Open a stream if the provider supplies no local path.
- To wrap an existing path, use Avalonia’s `(await storage.TryGetFileFromPathAsync(path))?.ToDialog()` or construct a `DesktopDialogStorageFile(path)`.

#### View lifecycle and custom views

- Avalonia’s `ViewClosingHandler` changed from `void(IView, CancelEventArgs)` to `Task<bool>(IView)`. Return `true` to approve closure or `false` to veto it.
- `IViewLoaded.OnLoaded` now runs once per opening, even if navigation reactivates the page or recreates its view.
- WPF convention lookup now maps exact `ViewModels` namespace segments to `Views` and replaces the trailing `ViewModel` type suffix with `View`. For `App.ViewModelTools.InvoiceViewModel`, it looks for `App.ViewModelTools.InvoiceView`. If your view is still in `App.ViewTools`, register it explicitly or override `GetViewName`.
- Implement `IView` directly for custom wrappers that used `ViewBase`.
- Replace `CreateWrapper` with `CreateViewWrapper` and return an uninitialized wrapper.
- Replace `HandleDialogEvents` with `RegisterView(model, view, owner)`.
- Use `SubscribeToViewEvents` for per-registration lifecycle forwarding. `ForwardViewEvents` and the protected `AsWrapper` hook were removed.

## 2.4 - 2026-09-04

This update fixes some memory management issues and addresses some other minor issues.

### Changed

- Replaced manual `CancellableActions.Add`/`Remove` registration with `RunAsync`, including safe concurrent cancellation and identity-based cleanup.
- `IDialogManager.HandleDialogEvents` now returns an `IDisposable` registration for explicit cleanup.

### Fixed

- In Navigation mode, views in WeakCache are no longer pinned and can be released if memory is needed.
- Prevented dialogs and view models from being retained after closing or after a show operation fails.
- Corrected event unsubscription in the WPF and Avalonia view wrappers.
- Ensured temporary owner windows and cancellable-dialog registrations are cleaned up when dialog operations fail.
- Made UI-thread dispatch tasks report exceptions instead of waiting indefinitely.
- Prevented duplicate or stale mobile back-navigation handlers.
- Ensured navigation views raise their `Loaded` and `Closed` events.
- Updated the demos to stop their clocks when dialogs close.

## 2.3 - 2026-04-24

- Updated to Avalonia v12

## 2.2 - 2026-03-05

- Updated all dependencies
- Now compile for .NET 8, .NET 10 and .NET Standard 2.0
- Enhanced package management in source code
- Updated demo projects to work with updated libraries

## 2.1 - 2023-12-30

This version introduces some breaking changes.

- StrongViewLocator must now have its registrations in its constructor. [See updated documentation.](docs/viewlocator.md#option-2-strongviewlocator). This change was required because 2 separate instances are created: one for `MvvmDialogs` and one for `Avalonia` defined in `App.axaml`.
- Now apply picker `SuggestedStartLocation` and `SuggestedFileName`. The property names and types have been modified.
- Complete overhaul and simplification of `FileSystem` classes. `IPathInfoFactory` and `IBookmarkFileSystem` have been removed. [See new documentation here.](docs/dialogs.md#cross-platform-file-access) `DialogStorageFile` got renamed to `DesktopDialogStorageFile` and `DesktopDialogStorageFactory` is available.

Other changes:

- Dialog show calls will now be ignored in design mode to avoid errors
- Updated `CrossPlatform.Browser` to run
- ViewLocatorBase now calls `CreateViewInstance` virtual method instead of `Activator.CreateInstance` for easier customization.

Happy New Year!! May 2024 be the best year in a while

## 2.0 - 2023-06-14

- Updated for Avalonia v11.0.0
- Changed license to MIT
- Removed AppSettings. Design was clumsy, and when it's actually needed, it doesn't work well with the modular design.
- AllowConcurrentDialogs option has been moved to the DialogManager
- Other options (in WPF) have been moved to the DialogFactory
- Avalonia.MessageBox: added an option to display message boxes as windows or popups. Option is available when configuring the DialogFactory: new DialogFactory().AddMessageBox(MessageBoxMode.Popup)

## 2.0-rc1 - 2023-06-10

- ViewModel event handling is now supported for ViewModels shown in DialogHost, FluentContentDialog and FluentTaskDialog
- DialogHost now supports mobile back button
- DialogHost can now display any type of content: ViewModel, Control, or direct content. Renamed ContentViewModel property to Content.
- Avalonia now targets .Net Standard 2.0
- Target Avalonia UI v2.0-rc1.1

## 2.0-preview7 - 2023-03-18

- Automatically set MainWindow in Avalonia when showing the first window

## 2.0-preview6 - 2023-03-06

- Async close confirmation now works properly with mobile navigation
- Added an application setting: AllowConcurrentDialogs. When False (default), it will wait for the previous dialog to close before showing the next one. If you call 3 message boxes at the same time, it will show the message boxes one after the other instead of 3 on top of each other.
- Added support for DialogHost.Avalonia popup views.
- Added support for  Aura.UI message boxes for MvvmDialogs v1.4.1 as Aura.UI does not yet support Avalonia11.

## 2.0-preview5 - 2023-03-02

StrongViewLocator to register ViewModel-View combinations in a strongly-typed way to avoid the use of reflection. Useful if you want to use Assembly Trimming! Works for both desktop and mobile and selects the View accordingly.

Sample ViewLocator registration:

```
locator = new StrongViewLocator() { ForceSinglePageNavigation = false }
    .Register<MainViewModel, MainView, MainWindow>()
    .Register<CurrentTimeViewModel, CurrentTimeView, CurrentTimeWindow>()
    .Register<ConfirmCloseViewModel, ConfirmCloseView, ConfirmCloseWindow>();

build.RegisterLazySingleton(() => (IDialogService)new DialogService(
    new DialogManager(viewLocator: locator),
    viewModelFactory: x => Locator.Current.GetService(x)));
```

It could be done even better. This StaticViewLocatorGenerator (usage here) could be adapted to be more generic and serve for our needs. It would use a Source Generator to generate ViewModel-View mapping at compile-time using naming standards and removing the need for reflection. If someone has experience with Source Generators, contribution is welcomed!

## 2.0-preview4 - 2023-02-22

- Fixed file dialogs filters that were broken
- Removed dependency on Reactive

## 2.0-preview3 - 2023-02-16

It now supports 'magic' mobile navigation on Android and iOS using the exact same API, allowing to convert MVVM desktop apps into mobile with very little efforts. Mobile back navigation is also automatically supported.

Documentation has been updated.

Supporting mobile navigation required extensive internal structural changes which resulted in very little changes to the API.

I believe that these are the only minor breaking changes

- The default ViewLocator now replaces ViewModel with Window on desktop and View on mobile. If you want the old standard of only replacing with View, you can easily create your ViewLocator with a single line to replace ViewModel with View.
- File/folder dialogs now return IDialogStorageFile and IDialogStorageFolder instead of string. To get the same path string you had before (on desktop), simply add .LocalPath.

Known limitations:

- Mobile views are held in a weak cache, and non-visible views should be released from memory when memory is needed. The unit test to ensure this happens does not currently pass. Contribution is welcomed to find the problem.
- Closing async cancellation does not yet work with mobile navigation

## 1.4.1 - 2022-09-03

Legacy Avalonia apps on this release can use the Aura.UI message-box provider. Install `HanumanInstitute.MvvmDialogs.Avalonia.AuraUI` and register `new DialogFactory().AddMessageBoxAuraUI()`.

- Renamed the new ViewLoaded/ViewClosing/ViewClosed methods to OnLoaded/OnClosing/OnClosed. Interface names remain the same.
- Fixed a crash with FluentAvalonia TaskDialog when pressing escape.
- When owner is null, it will now use the main window, or create a dummy window.

## 1.4.0 - 2022-08-29

Handling Loading, Closing and Closed events presents a few annoyances.

Loading is a common business concern. Why would you have to write code in your View for it?

Closing is generally used to display a confirmation before exit. Calling async code from the Closing event would require complex code, both in the ViewModel and the View.

Closed cannot even call a command via an XAML behavior!

As a simple solution, you can implement IViewLoaded, IViewClosing and/or IViewClosed from your ViewModel with no code required in your View.

- IViewLoaded, IViewClosing and IViewClosed interfaces have been added. See documentation.
- Owner parameters are now optional, it's up to the implementation as to whether or not it is supported
- IWindow has been renamed to IView
- Fixed a bug with Fluent TaskMessageBox

## 1.3.1 - 2022-07-01

- File dialog filters can now take extensions with or without the dot
- FluentAvalonia TaskDialog now supports default buttons
- Open/save file framework dialog settings are now more consistent in Avalonia and WPF

## 1.3.0 - 2022-06-16

- Calls will only be dispatched if not already on UI thread
- Redesigned FrameworkDialogFactory to be simpler and more modular
- MessageBox for Avalonia is now split into a separate assembly `HanumanInstitute.MvvmDialogs.Avalonia.MessageBox`, since Avalonia doesn't have built-in support for message boxes
- `MvvmDialogs.Avalonia`, removed reference to MessageBox.Avalonia
- Added preliminary support for FluentAvalonia `HanumanInstitute.MvvmDialogs.Avalonia.Fluent`

TODO:
- Support icons with Fluent MessageBox TaskDialogs
- Support more complex usage of Fluent dialogs

## 1.2.3 - 2022-06-07

- Fixed an issue with thread-safety

## 1.2.2 - 2022-06-07

- DialogManager is now thread-safe, dispatching UI calls to the UI thread
- Added optional `dispatcher` parameter to DialogManager

## 1.2.1 - 2022-05-29

Made the library more friendly for unit tests. One area that caused trouble is the creation of the
dialog view model `new MyDialogViewModel()`. If it has dependencies, you might use `Locator.MyDialogViewModel`,
but then that's not unit-test friendly.

As a solution, you will now create the view model using
`IDialogService.CreateViewModel<T>`.
It will call a ViewModelFactory function set in the DialogService constructor.

- Added `viewModelFactory` parameter to DialogService constructor
- Moved `viewLocator` constructor parameter from DialogService to DialogManager
- Updated all demos to use correct constructor parameters
- Updated all demos to use `IDialogService.CreateViewModel<T>`
- Added unit test sample project: `Demo.ModalDialog.Tests`

## 1.2.0 - 2022-05-28

- Logging is now done using standard `ILogger<DialogService>` interface. See doc
- Revamped the whole logging mechanisms
- All demos now output logs to the Debug window
- Added `IWindow.RefObj`, which can be implemented like this for custom dialogs: `public object RefObj => this;`
- `IDialogManager.ShowFrameworkDialogAsync` now takes an extra optional parameter `resultToString` to convert the result to string for logging. If null, it uses `object.ToString()`.
- Bug fix: `WPF.DialogService.ShowDialog` (sync method) was not working

## 1.1.0 - 2022-05-26

BREAKING CHANGES
- Remove `md:DialogServiceViews.IsRegistered="True"` from XAML.

If your convention is different than simply replacing 'ViewModel' with 'View':
- You must add a ViewLocator to your project (see doc)
- You must pass this ViewLocator to the DialogService constructor

Adopting Avalonia's ViewLocator design greatly simplifies the code and avoids duplicating the design.

- Internally, the following classes have been removed:
  `DialogTypeLocatorBase, DialogTypeLocatorCache,
  IDialogFactory, NamingConventionDialogTypeLocator, ReflectionDialogFactoryBase, ViewRegistration,
  DialogServiceViews, ReflectionDialogFactory`
- Renamed `IDialogTypeLocator` to `IViewLocator`
- Removed namespace `HanumanInstitute.MvvmDialogs.DialogTypeLocators`

`MvvmDialogs.Avalonia` is no longer signed because dependency `ReactiveUI` is not signed.

## 1.0.0 - 2022-05-07

Fork from FantasticFiasco/mvvm-dialogs

### Migrating from FantasticFiasco/mvvm-dialogs

- Reference the platform package in the application and use the `HanumanInstitute.MvvmDialogs` namespace in view models. WPF retains synchronous calls. Shared callers can use the async API.
- For `ViewModels.MainViewModel`, change the original `Views.Main` mapping to `Views.MainView` or register the old name explicitly. Remove `md:DialogServiceViews.IsRegistered="True"` from XAML. [View mapping](docs/viewlocator.md)
- Framework dialogs share the `HanumanInstitute.MvvmDialogs.FrameworkDialogs` settings namespace and return the selected file, folder, or button result. Use `OpenFolderDialog` for the former folder browser. Custom framework dialogs plug into the platform's factory chain. Map custom windows through `IView` and open them with the standard service calls. [Framework dialogs](docs/dialogs.md#framework-dialogs)
- Avalonia also uses the shared calls for mobile navigation. The dialog service connects close and activation requests to the view and supports logging through Microsoft.Extensions.Logging. [View lifecycle](docs/viewmodels.md#view-lifecycle)

### What's new:
- Support for Avalonia and WPF
- The core is now platform-agnostic

### TODO:
- UWP support
- Blazor support
- WinUI 3 support
- Improving tests
