using System.Collections.Specialized;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;

namespace MvvmDialogs.Samples.Controls;

/// <summary>
/// Shows the navigation history in order, with the current page in bold.
/// </summary>
public partial class NavigationBreadcrumb : ContentControl
{
    /// <summary>
    /// Identifies the history to show.
    /// </summary>
    public static readonly DependencyProperty NavigationHistoryProperty = DependencyProperty.Register(
        nameof(NavigationHistory),
        typeof(INavigationHistory),
        typeof(NavigationBreadcrumb),
        new PropertyMetadata(null, static (sender, _) => ((NavigationBreadcrumb)sender).Attach()));

    private readonly TextBlock _text = new()
    {
        TextWrapping = TextWrapping.Wrap,
        Opacity = 0.8
    };
    private INotifyCollectionChanged? _history;

    /// <summary>
    /// Listens to the history only while loaded, because the history outlives the page.
    /// </summary>
    public NavigationBreadcrumb()
    {
        Content = _text;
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
        _text.Inlines.Clear();
        foreach (var item in BreadcrumbItem.FromHistory(NavigationHistory?.History ?? []))
        {
            if (item.Separator is { } separator)
            {
                _text.Inlines.Add(new Run { Text = $"  {separator}  " });
            }
            _text.Inlines.Add(new Run
            {
                Text = item.Title,
                FontWeight = item.IsCurrent ? FontWeights.SemiBold : FontWeights.Normal
            });
        }
    }
}
