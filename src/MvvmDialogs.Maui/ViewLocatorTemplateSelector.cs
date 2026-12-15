namespace HanumanInstitute.MvvmDialogs.Maui;

/// <summary>
/// Selects reusable data templates that create content views
/// through the ViewLocator.
/// </summary>
public class ViewLocatorTemplateSelector : DataTemplateSelector
{
    private readonly Dictionary<(Type Model, Type View), DataTemplate> _templates = new();
    private readonly DataTemplate _textTemplate = new(static () =>
    {
        var label = new Label();
        label.SetBinding(Label.TextProperty, new Binding("."));
        return label;
    });
    private IViewLocator? _viewLocator;

    /// <summary>
    /// Gets or sets the locator used to resolve item views.
    /// </summary>
    public IViewLocator? ViewLocator
    {
        get => _viewLocator;
        set
        {
            _viewLocator = value;
            _templates.Clear();
        }
    }

    // Selects a reusable template for the mapped content view.
    // The item to display.
    // The element that hosts the item.
    // The mapped template, or a text template when no content view is mapped.
    /// <inheritdoc />
    protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
    {
        if (ViewLocatorPresenter.LocateContentView(ViewLocator, item) is not { } definition)
        {
            return _textTemplate;
        }

        var key = (item.GetType(), definition.ViewType);
        if (!_templates.TryGetValue(key, out var template))
        {
            template = new DataTemplate(definition.CreateFunc);
            _templates.Add(key, template);
        }

        return template;
    }
}
