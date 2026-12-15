---
name: mvvm-dialogs
description: Use when building or testing .NET apps with HanumanInstitute.MvvmDialogs. Covers dialog creation, view mapping, navigation, results and file pickers.
---

# MvvmDialogs

Keep View code-behind empty apart from framework initialization. Bind commands
and state. ViewModels implement `INotifyPropertyChanged` and use the shared
`IDialogService` for dialogs and navigation. Keep platform types and registration
in the UI project. Avoid event handlers in Views, ReactiveUI Interactions and
manual window management.

For platform setup and capabilities, use the [library documentation](https://github.com/mysteryx93/HanumanInstitute.MvvmDialogs)
matching the installed package version. For unreleased features, use the
guides in `docs/` from the same source revision.

## Wire the application

The locator maps models to views. Configure `viewModelFactory` to resolve every
model requested through `CreateViewModel<T>()`. Creation fails if the factory
is missing or returns null.

This Avalonia desktop example uses the Quickstart types and an existing
`IServiceCollection`.

```csharp
var locator = new StrongViewLocator();
locator.RegisterWindow<MainViewModel, MainWindow>();
locator.RegisterWindow<AddNameViewModel, AddNameWindow>();

services.AddTransient<MainViewModel>();
services.AddTransient<AddNameViewModel>();
services.AddSingleton<IDialogService>(provider => new DialogService(
    new DialogManager(viewLocator: locator),
    viewModelFactory: provider.GetService));
```

Prefer `StrongViewLocator` or `GeneratedViewLocator` for trimmed apps.
Register explicit mappings during composition or in the locator constructor.

- WPF and Avalonia windows use `RegisterWindow<TModel, TWindow>()`.
  Avalonia supports `Register<TModel, TView, TWindow>()` for both display modes.
- WinUI, Uno and MAUI use `Register<TModel, TView>()` for pages and dialog
  content. The manager creates windows. Map `NavigationManager` for a custom
  layout or navigation window.
- Godot support is experimental and unreleased. Use the checkout's
  `docs/godot.md` for scene bindings, overlays and dialog factories.

## Show and close

Create child dialogs with `CreateViewModel<T>()` and pass the calling ViewModel
as owner. Prefer a typed `IDialogService` extension for reusable dialogs.

```csharp
public static class DialogExtensions
{
    public static async Task<string?> ShowAddNameAsync(
        this IDialogService dialogs, INotifyPropertyChanged owner)
    {
        var child = dialogs.CreateViewModel<AddNameViewModel>();
        var accepted = await dialogs.ShowDialogAsync(owner, child);

        return accepted == true ? child.Name.Trim() : null;
    }
}
```

- `Show` starts non-modal presentation. Await `ShowAsync` to observe
  presentation, transition completion and failures.
- `ShowDialogAsync` waits for a modal window or page to close. Its model
  implements `IModalDialogViewModel`. Set `DialogResult` before raising
  `ICloseable.RequestClose`. Acceptance returns `true`, explicit cancellation
  `false` and dismissal without a result `null`. Closing the owner or host
  while the result is pending throws `OperationCanceledException`.
- In page navigation, pass `this` to stay in the owner's window. An ownerless
  page uses the main window. Use `NavigationAction.NewWindow` for a
  separate window where supported.
- Use `IViewClosing` for a close veto. Set `e.Cancel = true` in `OnClosing`
  to request `OnClosingAsync`. Clear it there to approve closure.

## Framework dialogs and tests

Use service methods such as `ShowMessageBoxAsync` and `ShowOpenFileDialogAsync`.
Handle cancelled selections. Dispose write streams to finish saving and
dispose each returned storage item after use, including multi-select results.

To test a caller, mock `IDialogService` creation and presentation. Check
what the caller does with the result. To test a typed extension, use a real
`DialogService` with a controlled `viewModelFactory` and mock `IDialogManager`.
Verify the owner, child and returned data without opening a window.
