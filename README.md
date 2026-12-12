<h1 align="center">
    <img src="https://raw.githubusercontent.com/FantasticFiasco/mvvm-dialogs/master/doc/resources/Icon_200x200.png" alt="MVVM Dialogs" width="200">
    <br>
    MVVM Dialogs
    <br>
</h1>

<h4 align="center">Simplifies dialogs access from view models when using MVVM in .NET</h4>

## Why MvvmDialogs?

It allows to leave your View code-behind entirely empty, without `Interaction` requests. You get a clean separation between the View and the ViewModels. You know the design is clean when all Views are empty of code.

It allows writing unit tests for view models in the same manner unit tests are written for other classes.

This matters especially in the era of AI building spaghetti code on auto-pilot. This allows you to entirely separate visual concerns from logic concerns. It forces AI to maintain a clean boundary that prevents spaghetti code creep.

It also gives you the possibility to switch the UI at any point with little efforts.

If you want to know what MVVM is and why it matters, check out my tutorial [Build Modern Cross-Platform Apps with .NET](https://github.com/mysteryx93/Modern.Net-Tutorial).
https
## UI Frameworks currently supported:

| Framework | Targets | NuGet |
| --- | --- | --- |
| [Avalonia](docs/avalonia.md) | Desktop, Mobile, Browser | [![Avalonia package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.Avalonia?logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.Avalonia) |
| [WPF](docs/wpf.md) | Desktop | [![WPF package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.Wpf?logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.Wpf) |
| [WinUI 3](docs/winui.md) | Windows | [![WinUI 3 package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.WinUI?logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.WinUI) |
| [MAUI](docs/maui.md) | Desktop, Mobile | [![MAUI package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.Maui?logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.Maui) |
| [Uno](docs/uno.md) | Desktop, Mobile, Browser | [![WinUI 3 package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.WinUI?logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.WinUI) |

[![Shared library package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs?label=Shared%20library&logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs)
[![Source generator package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.Generators?label=Source%20generator&logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.Generators)

## Handles

- Modal and child windows
- Recursive closure confirmation and veto
- File dialogs and file access across desktop, mobile and browser
- Message boxes and popups
- Single-page navigation mode and back button for mobile
- ViewModel as document tabs, or as dock panels

This documentation is for v3; [v2.4 is here.](docs/v2.4.md).

## Comparison

|                       | Commands | Navigation | Message boxes | File pickers | Dialogs | Close veto | URI routing | State persistence | Platforms |
|-----------------------|:------------:|:----------:|:-------------:|:------------:|:-------:|:----------:|:-----------:|:-----------------:|-----------|
| CommunityToolkit.Mvvm | ✓            | –          | –             | –            | –       | –          | –           | –                 | Any |
| Prism                 | ✓            | ✓          | ✓             | –            | ✓       | ✓          | ✓           | –                 | WPF, MAUI, Uno; Avalonia (community) |
| ReactiveUI            | ✓            | ✓          |– [2]        | –            | ✓       | –          | ✓           | –                 | WPF, WinForms, WinUI, MAUI, Avalonia, Uno, Blazor |
| MAUI Shell            | –            | ✓          | ✓             | ✓            | Popups  | Manual     | ✓           | –                 | MAUI |
| MvvmCross             | ✓            | ✓          | Plugins       | Plugins      | ✓       | –          | –           | ✓                 | Android, iOS, macOS, WPF, WinUI |
| Caliburn.Micro        | ✓            | ✓          | –             | –            | Windows | ✓          | –           | –                 | WPF, WinUI; Avalonia & MAUI in beta |
| Uno.Extensions        | ✓            | ✓          | ✓             | –            | ✓       | –          | ✓           | –                 | Uno |
| **MvvmDialogs**       | – [1]          | ✓          | ✓             | ✓            | ✓       | ✓          | –           | –                 | Avalonia, WPF, WinUI, Uno, MAUI |

[1]: Use any toolkit for properties and commands, usually ReactiveUI or CommunityToolkit.  
[2]: ReactiveUI Interactions can surface message-box style prompts, but the handlers live in the view.

### What MvvmDialogs does differently

- **Same call, different form.** `Show` and `ShowDialogAsync` open an owned window on desktop. On mobile, browser and single-view apps they become page navigation. View-model code stays identical; the host decides the form.
- **Navigation follows ownership.** Most frameworks give a global browser-style history (routes, deep links, a central stack). Here a page opens in the context of its owner. Close and Back participate in the ownership tree: an async veto can stop the owner from closing while children are still open. The same view models work as windows on desktop and as pages elsewhere without a global navigator.
- **One dialog surface across five frameworks.** Message boxes and file pickers share a single API. Files return as storage items that work on desktop, mobile and in the browser. The factory chain is open so apps can add their own dialog types.
- **Nothing on the view side.** No code-behind, base classes or XAML registration. View models implement small optional interfaces (`IModalDialogViewModel`, `ICloseable`, `IViewClosing`, `IViewLoaded`, `IViewLoading`…).
- **View location your way.** Naming conventions, explicit mappings, or a source-generated locator that is trimmable and AOT-safe.
- **Works with your stack.** Any view-model toolkit, any DI container. Tests mock `IDialogManager`.

### Compared

**CommunityToolkit.Mvvm**  
Pros: the standard way to write view models — generated properties and commands, a messenger, maintained by Microsoft.  
Why MvvmDialogs: partner, not alternative. The toolkit stops at the view model; this library starts there.

**Prism**  
Pros: full application framework with modules, regions, DI and navigation confirmation. Proven in large WPF apps.  
Why MvvmDialogs: view models never know view or region names. One navigation API across platforms. Message boxes and pickers included. Ownership-based navigation and close veto instead of a global history stack. No commercial license. Much simpler to use.

**ReactiveUI**  
Pros: reactive view models, typed bindings, the widest platform reach.  
Why MvvmDialogs: mostly complementary. Use ReactiveUI for the view-model layer; drop Interactions and let MvvmDialogs own dialogs, message boxes, file pickers and ownership-based navigation so the view stays free of code-behind.

**MvvmCross**  
Pros: ViewModel-first navigation onto native Android and iOS stacks, with state restored after process death. Closest in spirit to a pure view-model approach.  
Why MvvmDialogs: no app host or base classes. Covers Avalonia, MAUI, Uno and the web. Same view models open as windows or pages without a global navigator.

**Caliburn.Micro**  
Pros: strong convention-over-configuration (name matching removes most binding and wiring code) and conductors that manage screen lifecycle with close guards.  
Why MvvmDialogs: explicit registrations and source generators instead of reflection-based conventions — trimmable and AOT-safe. Ownership + async veto instead of conductor lifecycle alone. Stable support beyond Windows.

**Uno.Extensions**  
Pros: routes, message dialogs and app hosting integrated with Uno.  
Why MvvmDialogs: the same view models also run on Avalonia, WPF and MAUI. Navigation is ownership-scoped, not route-centric.

**View-first (MAUI Shell, React, Flutter)**  
Pros: screens are routes, so URLs, deep links, native Back and gestures come naturally.  
Why MvvmDialogs: screens are view models, not routes — testable without the UI, with awaitable results and close veto. The same view models also run as desktop windows where a global history stack is the wrong model.

## Generic Usage

The interface `IDialogService` provides a platform-agnostic way of managing dialogs:

```c#
using HanumanInstitute.MvvmDialogs

public class BaseViewModel : INotifyPropertyChanged
{
    private readonly IDialogService dialogService;

    public BaseViewModel(IDialogService dialogService)
    {
        this.dialogService = dialogService;
    }

    // ...

    private async Task ShowDialogAsync()
    {
        var vm = dialogService.CreateViewModel<AddTextViewModel>();

        bool? success = await dialogService.ShowDialogAsync(this, vm);
        if (success == true)
        {
            Results.Add(vm.Text);
        }
    }
}
```

## Documentation

- [ViewLocator](docs/viewlocator.md)
- [ViewModels](docs/viewmodels.md)
- [Dialogs](docs/dialogs.md)
- [CollectionView](docs/collectionview.md)
- [Templates](docs/templates.md)
- [Testing and logging](docs/testing.md)
- [Mvvm for Avalonia](docs/avalonia.md)
- [Mvvm for WPF](docs/wpf.md)
- [Mvvm for WinUI3](docs/winui.md)
- [Mvvm for MAUI](docs/maui.md)
- [Mvvm for Uno](docs/uno.md)
- [Agentic coding](docs/agents.md)

## Demos

[Demos are available for all platforms.](samples/)

Beginner: [Quickstart](samples/Avalonia/Quickstart) showing basic usage.

Intermediate: [Gallery](samples/Avalonia/Gallery) showing all common features.

Advanced: [Workspace](samples/Avalonia/Workspace) showing views in tabs and dock panels.

Pro: [PhotoCraft](samples/Avalonia/PhotoCraft) controlling an external app from ViewModel via custom IView.

## Credits

The original design came from [FantasticFiasco/mvvm-dialogs](https://github.com/FantasticFiasco/mvvm-dialogs). [Migration guide](CHANGELOG.md#migrating-from-fantasticfiascomvvm-dialogs)

## License

[MIT License](LICENSE.md)

## Author

[Etienne Charland](https://www.hanumaninstitute.com) — Coherence Programming | Reality Engineering | Soul Architect

### Dealing with structural failures?

[Consulting services available — including a free architectural coherence scan.](https://github.com/mysteryx93/Coherent-Agent-Architecture/blob/main/consulting/consulting.md)