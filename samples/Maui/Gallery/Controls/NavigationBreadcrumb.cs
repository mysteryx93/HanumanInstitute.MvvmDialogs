using System.Collections.Specialized;
using MvvmDialogs.Samples.Controls;

namespace MauiGallery.Controls;

/// <summary>
/// Shows the navigation history in order, with the current page in bold.
/// </summary>
public partial class NavigationBreadcrumb : Label
{
    /// <summary>
    /// Identifies the history to show.
    /// </summary>
    public static readonly BindableProperty NavigationHistoryProperty = BindableProperty.Create(
        nameof(NavigationHistory),
        typeof(INavigationHistory),
        typeof(NavigationBreadcrumb),
        propertyChanged: static (bindable, _, _) => ((NavigationBreadcrumb)bindable).Attach());

    private INotifyCollectionChanged? _history;

    /// <summary>
    /// Listens to the history only while loaded, because the history outlives the page.
    /// </summary>
    public NavigationBreadcrumb()
    {
        Opacity = 0.8;
        Loaded += (_, _) => Attach();
        Unloaded += (_, _) => Detach();
    }

    /// <summary>
    /// Gets or sets the history to show.
    /// </summary>
    public INavigationHistory? NavigationHistory
    {
        get => (INavigationHistory?)GetValue(NavigationHistoryProperty);
        set => SetValue(NavigationHistoryProperty, value);
    }

    private void Attach()
    {
        Detach();
        if (!IsLoaded)
        {
            return;
        }
        _history = NavigationHistory?.History as INotifyCollectionChanged;
        if (_history != null)
        {
            _history.CollectionChanged += Refresh;
        }
        Refresh(null, null);
    }

    private void Detach()
    {
        if (_history != null)
        {
            _history.CollectionChanged -= Refresh;
            _history = null;
        }
    }

    private void Refresh(object? sender, NotifyCollectionChangedEventArgs? e)
    {
        var text = new FormattedString();
        foreach (var item in BreadcrumbItem.FromHistory(NavigationHistory?.History ?? []))
        {
            if (item.Separator is { } separator)
            {
                text.Spans.Add(new Span { Text = $"  {separator}  " });
            }
            text.Spans.Add(new Span
            {
                Text = item.Title,
                FontAttributes = item.IsCurrent ? FontAttributes.Bold : FontAttributes.None
            });
        }
        FormattedText = text;
    }
}
