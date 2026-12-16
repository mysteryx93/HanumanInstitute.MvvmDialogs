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

Use the [ViewLocator](viewlocator.md) to bind ViewModel types to their Views, instead of declaring a template for each type. With the app-level setup of your platform, bind `ItemsSource` to `Documents` and let the locator choose the view for each item.

Define the locator in `App.xaml` to resolve views by convention.

The dialog service uses a locator too. To avoid creating the class twice, get it from the app resources in your app startup and pass it to `DialogManager`.

To show a located view inside a layout of your own, place a `ViewLocatorPresenter` and set its `ViewLocator`. It displays the view of its data context in WPF, WinUI, Uno and MAUI.

Setup for each platform: [Avalonia](avalonia.md#data-templates) · [WPF](wpf.md#data-templates) · [WinUI and Uno](winui.md#data-templates) · [.NET MAUI](maui.md#data-templates)
