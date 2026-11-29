# ViewLocator Mapping

MvvmDialogs uses a view locator to find and create the view for a view model. To use a different locator, pass it to your platform's `DialogManager` as the `viewLocator` argument.

## Option 1: ViewLocatorBase

`new DialogService()` uses `ViewLocatorBase`. It uses reflection to look for a view by convention. See Naming Convention below. For trimmed apps, use `StrongViewLocator` or `GeneratedViewLocator`.

To customize the lookup, inherit from `ViewLocatorBase`. Override `GetViewName` for naming, `CreateViewInstance` for construction, or `Locate` to select views directly.

## Option 2: StrongViewLocator

Use `StrongViewLocator` to register individual pairs explicitly. The registration uses direct references to view constructors, so it works with assembly trimming. Register each view model type you want the locator to resolve.

```csharp
var locator = new StrongViewLocator();
locator.RegisterWindow<EditViewModel, EditWindow>();
var dialogs = new DialogService(new DialogManager(viewLocator: locator));
```

All platforms provide `RegisterWindow<TViewModel, TWindow>()` for windows and `RegisterCustom<TViewModel, TView>()` for custom `IView` implementations.

On Avalonia, use `Register<EditViewModel, EditView, EditWindow>()` to supply both a navigation view and a desktop window. The locator picks the view for the active display mode at lookup. To force single-page navigation on desktop, set `ForceSinglePageNavigation` before registering.

On WinUI, Uno, and MAUI, use `Register<TViewModel, TView>()` for navigation views and dialog content inside an existing windo and map it to a view.w. A window registered with `RegisterWindow` hosts its own navigation stack.

[Workspace registrations in `Composition.Configure`](../samples/Avalonia/Workspace/Workspace/Composition.cs#L17)

Subclass `StrongViewLocator` to register views in its constructor or override `TryLocate` to customize lookup.

## Option 3: ViewLocatorGenerator

Add `HanumanInstitute.MvvmDialogs.Generators` NuGet package to your project.

The generator emits a partial `GeneratedViewLocator` in your project's `RootNamespace` in `GeneratedViewLocator.g.cs`. Pass an instance to `DialogManager`.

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

Implement `IViewLocator` directly by providing `Locate` and `Create`.

On Avalonia, implement `IDataTemplate` and add the locator to `Application.DataTemplates` to reuse it for embedded views. To opt into single-page navigation on desktop, implement `IViewLocatorNavigation` and have `UseSinglePageNavigation` return `true` when `DialogManager` is created.

## Default Naming Convention

The default convention maps `ViewModels` namespace segments to `Views` and replaces the terminal `ViewModel` suffix of the innermost type with `View`. `MyApp.ViewModels.EditViewModel` maps to `MyApp.Views.EditView`.

In Avalonia, `EditView` can be a desktop `Window` or a navigation `UserControl`. If you support both modes, use `EditView` for navigation and `EditWindow` for desktop. A standalone `EditWindow` also works.

Avalonia can use the same naming convention for embedded views. [ViewLocator as a data template](templates.md#avalonia)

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
`suffixViewModel`, `suffixView`, `suffixWindow`: Overrides the suffix replace at the end of file names. (optional)  

 Subnamespaces are preserved, so `Billing.ViewModels.Invoices.InvoiceViewModel` maps to `Billing.Views.Invoices.InvoiceView`.

### Obsolete: XAML Registrations

As of v1.1, remove `md:DialogServiceViews.IsRegistered="True"` from existing XAML.
