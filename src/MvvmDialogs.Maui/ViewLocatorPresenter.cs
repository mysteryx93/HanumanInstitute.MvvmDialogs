namespace HanumanInstitute.MvvmDialogs.Maui;

/// <summary>
/// Hosts the view that the locator creates for the current binding context.
/// </summary>
public partial class ViewLocatorPresenter : ContentView
{
    /// <summary>
    /// Identifies the locator used to resolve the current item's view.
    /// </summary>
    public static readonly BindableProperty ViewLocatorProperty = BindableProperty.Create(
        nameof(ViewLocator),
        typeof(IViewLocator),
        typeof(ViewLocatorPresenter),
        propertyChanged: static (bindable, _, _) => ((ViewLocatorPresenter)bindable).RefreshContent());

    /// <summary>
    /// Gets or sets the locator that creates the view for the current item.
    /// </summary>
    public IViewLocator? ViewLocator
    {
        get => (IViewLocator?)GetValue(ViewLocatorProperty);
        set => SetValue(ViewLocatorProperty, value);
    }

    /// <summary>
    /// Updates the hosted view when the presenter is bound to another item.
    /// </summary>
    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        RefreshContent();
    }

    // Resolves the view definition shared by template selection and presentation.
    // The locator configured for the app or control.
    // The item to display.
    // The mapped content view definition, or null if none is available.
    internal static ViewDefinition? LocateContentView(IViewLocator? locator, object? item)
    {
        if (item is null || locator is null)
        {
            return null;
        }

        try
        {
            var definition = locator.Locate(item);
            return definition.TypeDerivesFrom<View>() ? definition : null;
        }
        catch (TypeLoadException)
        {
            return null;
        }
    }

    // Replaces content when the presenter receives a new model. The view inherits the binding context.
    private void RefreshContent() =>
        Content = LocateContentView(ViewLocator, BindingContext) is { } definition ? (View)definition.Create() : null;
}
