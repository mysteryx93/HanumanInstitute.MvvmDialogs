# Data templates

XAML data templates allow displaying a ViewModel directly inside a view.

## ViewModel lifecycle

To respect [ViewModel Lifecycle events and close veto](viewmodels.md), such as for document tabs, bind to [WorkspaceCollectionView](collectionview.md) and close tabs with `RequestCloseAsync`.

If a templated ViewModel opens dialogs, give it an `Owner` property. Set `Owner` to the registered ViewModel of the containing window or navigation page and pass it to calls such as `ShowMessageBoxAsync(Owner, ...)`.

## Inline templates

Bind `ItemsSource` to the ViewModel collection and declare the view for each item in `ItemTemplate`.

```xml
<ListBox ItemsSource="{Binding Documents}">
    <ListBox.ItemTemplate>
        <DataTemplate>
            <views:DocumentView />
        </DataTemplate>
    </ListBox.ItemTemplate>
</ListBox>
```

Use `ListView` in WinUI and Uno or `CollectionView` in .NET MAUI. Each `DocumentView` receives its item as its `DataContext` (`BindingContext` in .NET MAUI).

## Page and app templates by type

In Avalonia and WPF, a `DataTemplate` with a `DataType` maps a ViewModel type to a view.

**Avalonia** places the template in the page or window's `DataTemplates` for local lookup or in `Application.DataTemplates` for app-wide lookup.

```xml
<Application.DataTemplates>
    <DataTemplate DataType="vm:DocumentViewModel">
        <views:DocumentView />
    </DataTemplate>
</Application.DataTemplates>
```

For **WPF**, place the template in the page or window's `Resources` for local lookup or in `Application.Resources` for app-wide lookup.

```xml
<Application.Resources>
    <DataTemplate DataType="{x:Type vm:DocumentViewModel}">
        <views:DocumentView />
    </DataTemplate>
</Application.Resources>
```

Bind the list to `Documents` as before and omit `ItemTemplate`. The list displays each `DocumentViewModel` with `DocumentView`.

```xml
<ListBox ItemsSource="{Binding Documents}" />
```

## Template selectors

Use the [ViewLocator](viewlocator.md) to bind ViewModel types to their Views, instead of declaring a template for each type. With the app-level setup below, bind `ItemsSource` to `Documents` and let the locator choose the view for each item.

Define the locator in `App.xaml` to resolve views by convention.

The dialog service uses a locator too. To avoid creating the class twice, get it from the app resources in your app startup and pass it to `DialogManager`. Each example below ends with the C# line to get it.

To show a located view inside a layout of your own, place a `ViewLocatorPresenter` and set its `ViewLocator`. It displays the view of its data context in WPF, WinUI, Uno and MAUI.

### Avalonia

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:md="using:HanumanInstitute.MvvmDialogs.Avalonia">
    <Application.DataTemplates>
        <!-- Your ViewLocator goes here -->
        <md:ViewLocatorBase />
    </Application.DataTemplates>
</Application>
```

```csharp
var locator = Application.Current?.DataTemplates.OfType<ViewLocatorBase>().FirstOrDefault() ?? new ViewLocatorBase();
```

### WPF

```xml
<Application xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:md="clr-namespace:HanumanInstitute.MvvmDialogs.Wpf;assembly=HanumanInstitute.MvvmDialogs.Wpf">
    <Application.Resources>
        <!-- Your ViewLocator goes here -->
        <md:ViewLocatorBase x:Key="ViewLocator" />
        <md:ViewLocatorTemplateSelector x:Key="ViewTemplates" ViewLocator="{StaticResource ViewLocator}">
            <md:ViewLocatorTemplateSelector.Template>
                <DataTemplate>
                    <md:ViewLocatorPresenter ViewLocator="{StaticResource ViewLocator}" />
                </DataTemplate>
            </md:ViewLocatorTemplateSelector.Template>
        </md:ViewLocatorTemplateSelector>
        <Style TargetType="ContentControl">
            <Setter Property="ContentTemplateSelector" Value="{StaticResource ViewTemplates}" />
        </Style>
        <Style TargetType="ListBox">
            <Setter Property="ItemTemplateSelector" Value="{StaticResource ViewTemplates}" />
        </Style>
        <Style TargetType="TabControl">
            <Setter Property="ContentTemplateSelector" Value="{StaticResource ViewTemplates}" />
        </Style>
    </Application.Resources>
</Application>
```

```csharp
var locator = (ViewLocatorBase?)Application.Current?.TryFindResource("ViewLocator") ?? new();
```

### WinUI and Uno

```xml
<Application xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:md="using:HanumanInstitute.MvvmDialogs.WinUI">
    <Application.Resources>
        <ResourceDictionary>
            <!-- Your ViewLocator goes here -->
            <md:ViewLocatorBase x:Key="ViewLocator" />
            <md:ViewLocatorTemplateSelector x:Key="ViewTemplates" ViewLocator="{StaticResource ViewLocator}">
                <md:ViewLocatorTemplateSelector.Template>
                    <DataTemplate>
                        <md:ViewLocatorPresenter ViewLocator="{StaticResource ViewLocator}" />
                    </DataTemplate>
                </md:ViewLocatorTemplateSelector.Template>
            </md:ViewLocatorTemplateSelector>
            <Style TargetType="ContentControl">
                <Setter Property="ContentTemplateSelector" Value="{StaticResource ViewTemplates}" />
            </Style>
            <Style TargetType="ListView">
                <Setter Property="ItemTemplateSelector" Value="{StaticResource ViewTemplates}" />
            </Style>
            <Style TargetType="GridView">
                <Setter Property="ItemTemplateSelector" Value="{StaticResource ViewTemplates}" />
            </Style>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

```csharp
var locator = Application.Current.Resources.TryGetValue("ViewLocator", out var resource) ? (ViewLocatorBase)resource : new();
```

### .NET MAUI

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

```csharp
var locator = Application.Current!.Resources.TryGetValue("ViewLocator", out var resource) ? (ViewLocatorBase)resource : new();
```