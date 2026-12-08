using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

namespace MvvmDialogs.Samples.Maui;

public class TabHost : ContentView
{
    public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(TabHost),
        propertyChanged: (host, _, _) => ((TabHost)host).ResetContent());

    public static readonly BindableProperty HeaderTemplateProperty = BindableProperty.Create(
        nameof(HeaderTemplate),
        typeof(DataTemplate),
        typeof(TabHost));

    public static readonly BindableProperty ContentTemplateProperty = BindableProperty.Create(
        nameof(ContentTemplate),
        typeof(DataTemplate),
        typeof(TabHost),
        propertyChanged: (host, _, _) => ((TabHost)host).ResetContent());

    public static readonly BindableProperty HeaderEndContentProperty = BindableProperty.Create(
        nameof(HeaderEndContent),
        typeof(View),
        typeof(TabHost),
        propertyChanged: (host, _, value) => ((TabHost)host)._headerEnd.Content = (View?)value);

    public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(
        nameof(SelectedItem),
        typeof(object),
        typeof(TabHost),
        defaultBindingMode: BindingMode.TwoWay,
        propertyChanged: (host, _, _) => ((TabHost)host).ShowSelectedContent());

    private readonly Grid _body = new();
    private readonly ContentView _headerEnd = new();
    private readonly Dictionary<object, ContentView> _pages = new(ReferenceEqualityComparer.Instance);
    private INotifyCollectionChanged? _observedItems;
    private ContentView? _visiblePage;

    public TabHost()
    {
        var headers = new CollectionView
        {
            ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Horizontal)
            {
                ItemSpacing = 4
            },
            SelectionMode = SelectionMode.Single,
            HeightRequest = 48
        };
        headers.SetBinding(ItemsView.ItemsSourceProperty, new Binding(nameof(ItemsSource), source: this));
        headers.SetBinding(ItemsView.ItemTemplateProperty, new Binding(nameof(HeaderTemplate), source: this));
        headers.SetBinding(SelectableItemsView.SelectedItemProperty, new Binding(nameof(SelectedItem), BindingMode.TwoWay, source: this));

        var layout = new Grid
        {
            RowDefinitions =
            {
                new(GridLength.Auto),
                new(GridLength.Star)
            },
            RowSpacing = 4
        };
        Grid.SetRow(_body, 1);
        var headerRow = new Grid
        {
            ColumnDefinitions =
            {
                new(GridLength.Star),
                new(GridLength.Auto)
            },
            ColumnSpacing = 8
        };
        Grid.SetColumn(_headerEnd, 1);
        headerRow.Children.Add(headers);
        headerRow.Children.Add(_headerEnd);
        layout.Children.Add(headerRow);
        layout.Children.Add(_body);
        Content = layout;
        Loaded += (_, _) =>
        {
            ObserveItems();
            RemoveClosedPages();
            ShowSelectedContent();
        };
        Unloaded += (_, _) => StopObservingItems();
    }

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public DataTemplate? HeaderTemplate
    {
        get => (DataTemplate?)GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public View? HeaderEndContent
    {
        get => (View?)GetValue(HeaderEndContentProperty);
        set => SetValue(HeaderEndContentProperty, value);
    }

    public DataTemplate? ContentTemplate
    {
        get => (DataTemplate?)GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    // A new item source or template starts a new set of pages.
    private void ResetContent()
    {
        StopObservingItems();
        if (IsLoaded)
        {
            ObserveItems();
        }
        _visiblePage = null;
        _pages.Clear();
        _body.Children.Clear();
        ShowSelectedContent();
    }

    // Observe membership while attached to the window.
    private void ObserveItems()
    {
        if (_observedItems == null && ItemsSource is INotifyCollectionChanged items)
        {
            _observedItems = items;
            items.CollectionChanged += OnItemsChanged;
        }
    }

    // Allow a detached host to be collected independently of its item source.
    private void StopObservingItems()
    {
        if (_observedItems != null)
        {
            _observedItems.CollectionChanged -= OnItemsChanged;
            _observedItems = null;
        }
    }

    // Release pages for closed items even when the selection did not change.
    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RemoveClosedPages();
        ShowSelectedContent();
    }

    // Check membership by identity so a reset can preserve views for surviving tabs.
    private void RemoveClosedPages()
    {
        if (_pages.Count == 0 || ItemsSource == null)
        {
            return;
        }

        var openItems = ItemsSource.Cast<object>().ToHashSet(ReferenceEqualityComparer.Instance);
        foreach (var item in _pages.Keys.Where(x => !openItems.Contains(x)).ToArray())
        {
            var page = _pages[item];
            if (ReferenceEquals(_visiblePage, page))
            {
                _visiblePage = null;
            }
            _body.Children.Remove(page);
            _pages.Remove(item);
        }
    }

    // Keep inactive pages attached so their native editors retain selection and scroll state.
    private void ShowSelectedContent()
    {
        ContentView? page = null;
        if (SelectedItem is { } item && ContentTemplate is { } template &&
            ItemsSource?.Cast<object>().Any(x => ReferenceEquals(x, item)) == true &&
            !_pages.TryGetValue(item, out page))
        {
            if (template is DataTemplateSelector selector)
            {
                template = selector.SelectTemplate(item, this);
            }
            var view = (View)template.CreateContent();
            page = new ContentView
            {
                BindingContext = item,
                Content = view,
                IsVisible = false
            };
            _pages.Add(item, page);
            _body.Children.Add(page);
        }

        if (ReferenceEquals(_visiblePage, page))
        {
            return;
        }
        if (_visiblePage != null)
        {
            _visiblePage.IsVisible = false;
        }
        _visiblePage = page;
        if (page != null)
        {
            page.IsVisible = true;
        }
    }
}
