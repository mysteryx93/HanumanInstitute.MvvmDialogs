---
name: mvvm-dialogs
description: Use when working in .NET with HanumanInstitute.MvvmDialogs (Avalonia, WPF, WinUI, MAUI, Uno). Enforces the hard boundary between ViewModels and Views — empty code-behind, correct IDialogService usage, ViewLocator registration, and unit-testable dialog creation.
---

# MvvmDialogs Skill

This library exists to keep a hard wall between View logic and backend logic. The primary enforcement mechanism is empty View code-behind.

## Non-negotiable rules

1. Views must have empty code-behind.  
   No event handlers, no dialog logic, no Interaction requests, no state management in the View. If a View needs code, the design is wrong.

2. All dialog and window lifetime lives on the ViewModel side through `IDialogService`.

3. Never `new` a dialog ViewModel.  
   Always create it with:
   ```csharp
   var vm = dialogService.CreateViewModel<TViewModel>();
   ```
   This routes through the configured `viewModelFactory` and keeps the code unit-testable.

4. Never reference UI types from ViewModels.  
   ViewModels may only depend on `HanumanInstitute.MvvmDialogs` (the shared package). Platform packages stay in the UI layer.

## Correct basic usage

```csharp
public class ParentViewModel : INotifyPropertyChanged
{
    private readonly IDialogService _dialogService;

    public ParentViewModel(IDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    private async Task ShowSomethingAsync()
    {
        var vm = _dialogService.CreateViewModel<ChildViewModel>();
        // optionally configure vm here

        bool? result = await _dialogService.ShowDialogAsync(this, vm);

        if (result == true)
        {
            // use data from vm
        }
    }
}
```

- `Show(...)` → non-modal
- `ShowDialogAsync(...)` → modal (or navigation page depending on platform)

Prefer strongly-typed extension methods for your own dialogs:

```csharp
public static class DialogExtensions
{
    public static async Task<PresetItem?> ShowLoadPresetAsync(
        this IDialogService dialog, INotifyPropertyChanged owner)
    {
        var vm = dialog.CreateViewModel<SelectPresetViewModel>();
        vm.Load();
        var ok = await dialog.ShowDialogAsync(owner, vm);
        return ok == true ? vm.SelectedItem : null;
    }
}
```

## View registration (StrongViewLocator)

Registrations belong in the locator constructor (required since recent versions):

```csharp
public class AppViewLocator : StrongViewLocator
{
    public AppViewLocator()
    {
        RegisterWindow<MainViewModel, MainWindow>();
        RegisterWindow<EditViewModel, EditWindow>();
        // Avalonia navigation + window:
        // Register<EditViewModel, EditView, EditWindow>();
    }
}
```

Then:

```csharp
var dialogService = new DialogService(
    new DialogManager(viewLocator: new AppViewLocator()));
```

Prefer `StrongViewLocator` or the source generator over the reflection-based `ViewLocatorBase` for trimming and clarity.

## Closing and result

Dialog ViewModels that return a result should implement `IModalDialogViewModel` (or raise the close request appropriately).  
The `bool?` returned by `ShowDialogAsync` is the dialog result. Additional data lives on the ViewModel itself.

## File / folder / message dialogs

Always go through the service abstractions (`ShowOpenFileDialogAsync`, `ShowSaveFileDialogAsync`, `ShowMessageBoxAsync`, etc.).  
Do not call platform-specific picker APIs from ViewModels.

Dispose every `IDialogStorageFile` / `IDialogStorageFolder` you receive.

## What agents must not do

- Put any logic in View code-behind
- Call `new SomeDialogViewModel()`
- Reference Avalonia/WPF/WinUI types from ViewModels
- Use ReactiveUI Interactions or similar request patterns
- Implement custom dialog lifetime outside `IDialogService`
- Leave Views with code just because it is “convenient”

## Goal

When this skill is active, generated code must keep every View’s code-behind empty and route all dialog and window concerns through `IDialogService`. That is the boundary.
