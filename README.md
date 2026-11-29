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
| [Godot](docs/godot.md) | Desktop | Build from source |
| [WPF](docs/wpf.md) | Desktop | [![WPF package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.Wpf?logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.Wpf) |
| [WinUI 3](docs/winui.md) | Windows | [![WinUI 3 package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.WinUI?logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.WinUI) |
| [MAUI](docs/maui.md) | Desktop, Mobile | [![MAUI package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.Maui?logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.Maui) |
| [Uno](docs/uno.md) | Desktop, Mobile, Browser | [![Uno package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.Uno?logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.Uno) |

[![Shared library package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs?label=Shared%20library&logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs)
[![Source generator package](https://img.shields.io/nuget/vpre/HanumanInstitute.MvvmDialogs.Generators?label=Source%20generator&logo=nuget)](https://www.nuget.org/packages/HanumanInstitute.MvvmDialogs.Generators)

## Handles

- Modal and child windows
- Recursive closure confirmation and veto
- File dialogs and access
- Message boxes and popups
- Single-page navigation mode and back button for mobile
- ViewModel as document tabs, or as dock panels, with custom implementation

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

Meanwhile...
- You can use IDialogService within class libraries that have no reference to Avalonia nor Wpf (referencing only `HanumanInstitute.MvvmDialogs`)
- It is friendly for unit tests

## Documentation

- [ViewLocator](docs/viewlocator.md)
- [ViewModels](docs/viewmodels.md)
- [Dialogs](docs/dialogs.md)
- [CollectionView](docs/collectionview.md)
- [Templates](docs/templates.md)
- [Testing and logging](docs/testing.md)
- [Mvvm for Avalonia](docs/avalonia.md)
- [Mvvm for Godot](docs/godot.md)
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

The Godot integration draws inspiration from [Cholopol’s Dot-Pudica Framework](https://github.com/Cholopol/dot-pudica-framework/).

## License

[MIT License](LICENSE.md)

## Author

[Etienne Charland](https://www.hanumaninstitute.com) — Coherence Programming | Reality Engineering | Soul Architect

### Dealing with structural failures?

[Consulting services available — including a free architectural coherence scan.](docs/consulting/consulting.md)