# ViewLocator Mapping

MvvmDialogs uses a view locator to find and create the view for a view model. To use a different locator, pass it to your platform's `DialogManager` as the `viewLocator` argument.

## Option 1: ViewLocatorBase

`new DialogService()` uses `ViewLocatorBase`. It uses reflection to look for a view by convention. See Naming Convention below. For trimmed apps, use `StrongViewLocator` or `GeneratedViewLocator`.

To customize the lookup, inherit from `ViewLocatorBase`. Override `GetViewName` for naming, `CreateViewInstance` for construction, or `Locate` to select views directly.

Create `NavigationManagerView` and `NavigationManagerWindow` in your app's `Views` namespace to override the navigation layout and window.

## Option 2: StrongViewLocator

Use `StrongViewLocator` to register individual pairs explicitly. The registration uses direct references to views so it works with assembly trimming. Register each view model type you want the locator to resolve.

```csharp
var locator = new StrongViewLocator();
locator.Register<EditViewModel, EditView>();
var dialogs = new DialogService(new DialogManager(viewLocator: locator));
```

Each of these methods also accepts a lambda expression instead of the type for manual creation.

**Register<TViewModel, TView>()**: Maps a view model to a view. Use it for pages, dialog content, and embedded controls. In WinUI and Uno, map a dialog to a `ContentDialog` to open it as a popup with `ShowDialogAsync`.

**RegisterWindow<TViewModel, TWindow>()**: Maps a view model to a window in WPF and Avalonia.

**Register<TViewModel, TView, TWindow>()**: Registers both a view and a window for the same view model, as Avalonia supports both. The locator picks the view for the active display mode at lookup. To force single-page navigation on desktop, set `ForceSinglePageNavigation` before registering.

**RegisterCustom<TViewModel, TView>()**: Registers a custom implementation of `IView`.

Subclass `StrongViewLocator` to register views in its constructor or override `TryLocate` to customize lookup.

Navigation mode uses a default layout and window which you can override from here.

**RegisterNavigationLayout\<TView>()**: Replaces the layout around the pages.

**RegisterNavigationWindow\<TWindow>()**: Replaces the window.

```csharp
RegisterNavigationWindow(() => new Window { Title = "My app" });
```

## Option 3: ViewLocatorGenerator

Add `HanumanInstitute.MvvmDialogs.Generators` NuGet package to your project.

The generator emits a public partial `GeneratedViewLocator` in your project's `RootNamespace` in `GeneratedViewLocator.g.cs`. Pass an instance to `DialogManager`.

```csharp
var dialogs = new DialogService(new DialogManager(viewLocator: new GeneratedViewLocator()));
```

When one compilation references several supported UI platforms, the generator prefixes the locator class name with the platform, for example `WpfGeneratedViewLocator` and `AvaloniaGeneratedViewLocator`.

The generator requires C# 9 or later. For WPF projects targeting .NET Framework that use the default C# 7.3, use `StrongViewLocator`.

### Extend GeneratedViewLocator

Create `ViewLocator.cs` in the same namespace as the generated class and declare `partial class GeneratedViewLocator`. Use its constructor to register extra types with the `StrongViewLocator` methods. These registrations take precedence over generated mappings on that instance.

```csharp
partial class GeneratedViewLocator
{
    public GeneratedViewLocator()
    {
        Register<MainViewModel, MainView>();
    }
}
```

Override `protected ViewDefinition? FindView(object model)` to customize resolution. Return a `ViewDefinition` for models you handle and call `base.FindView(model)` for the normal lookup. Avalonia also uses `FindView` for data templates.

## Option 4: custom IViewLocator

**IViewLocator.Locate**: Get the view type based on the specified view model.

**IViewLocator.Create**: Creates a view based on the specified view model.


**IDataTemplate.Match** (Avalonia): Add the locator to `Application.DataTemplates` to reuse it for embedded views.

**IViewLocatorNavigation.ForceSinglePageNavigation** (Avalonia): Gets whether to enable single-page navigation regardless of the application lifetime.

**INavigationWindowLocator.LocateNavigationWindow**: Supplies a custom navigation window.

## Default Naming Convention

The default convention maps `ViewModels` namespace segments to `Views` and replaces the terminal `ViewModel` suffix of the innermost type with `View`, or appends `View` when the type has no `ViewModel` suffix. `MyApp.ViewModels.EditViewModel` maps to `MyApp.Views.EditView`, and `MyApp.ViewModels.Settings` maps to `MyApp.Views.SettingsView`.

In Avalonia, `EditView` can be a desktop `Window` or a navigation `UserControl`. If you support both modes, use `EditView` for navigation and `EditWindow` for desktop. A standalone `EditWindow` also works.

Avalonia can use the same naming convention for embedded views. [ViewLocator as a data template](templates.md#avalonia)

### Navigation views

The navigation of each window, `NavigationManager`, follows the same convention: its layout is `NavigationManagerView` and its custom window is `NavigationManagerWindow`. Because `NavigationManager` belongs to the library, these views are looked up in the app's `Views` namespace: `{RootNamespace}.Views` for the generated locator, and `{assembly name}.Views` of the configuration assembly for `ViewLocatorBase`. A `ViewLocator.json` rule for the library's navigation namespace replaces that default.

```json
[
  {
    "viewModelAssembly": "HanumanInstitute.MvvmDialogs.Avalonia",
    "viewModelNamespace": "HanumanInstitute.MvvmDialogs.Avalonia.Navigation",
    "viewNamespace": "MyApp.Shell"
  }
]
```

The layout and the window are located separately. The window contains the layout; without a layout, the window's own content hosts the pages, or the pages fill the window. Without a custom window, the dialog manager creates a plain one. A single-view Avalonia application uses only the layout.

## ViewLocator.json

Add `ViewLocator.json` file to configure namespaces and assemblies. It works for both option 1 and 3.

For `ViewLocatorBase`, embed the file as resource.

```xml
<ItemGroup>
  <EmbeddedResource Include="ViewLocator.json" LogicalName="ViewLocator.json" />
</ItemGroup>
```

For `ViewLocatorGenerator`, add it as a compiler input.

```xml
<ItemGroup>
  <AdditionalFiles Include="ViewLocator.json" />
</ItemGroup>
```

Configure a list of mappings. Assembly fields are optional (current assembly by default).

```json
[
  {
    "viewModelAssembly": "Billing.Presentation",
    "viewModelNamespace": "Billing.ViewModels",
    "viewAssembly": "Billing.Views",
    "viewNamespace": "Billing.Views",
    "suffixViewModel": "ViewModel",
    "suffixView": "View",
    "suffixWindow": "Window"
  }
]
```

One JSON entry in the dictionary per folder to map.

`viewModelAssembly`: The assembly containing the ViewModels. Use simple assembly names. (optional)  
`viewModelNamespace`: The namespace containing the ViewModels.  
`viewAssembly`: The assembly containing the Views. (optional)  
`viewNamespace`: The namespace containing the Views.  
`suffixViewModel`, `suffixView`, `suffixWindow`: Overrides the suffixes. A model name ending with `suffixViewModel` has it replaced; other names get `suffixView` or `suffixWindow` appended. (optional)  

Subnamespaces are preserved, so `Billing.ViewModels.Invoices.InvoiceViewModel` maps to `Billing.Views.Invoices.InvoiceView`.

### Obsolete: XAML Registrations

As of v1.1, remove `md:DialogServiceViews.IsRegistered="True"` from existing XAML.
