namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Locates views using the Avalonia mappings generated at compile time.
/// </summary>
public abstract class GeneratedViewLocatorBase : StrongViewLocator
{
    private static readonly GeneratedViewRegistry s_desktopViews = new();
    private static readonly GeneratedViewRegistry s_navigationViews = new();

    /// <summary>
    /// Registers a mapping emitted by the view locator generator for the specified display mode.
    /// </summary>
    /// <param name="viewModel">The exact view model type to register.</param>
    /// <param name="definition">The view type and its factory.</param>
    /// <param name="navigation">True for single-page navigation or false for desktop mode.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void RegisterGenerated(Type viewModel, ViewDefinition definition, bool navigation) =>
        ViewsFor(navigation).Register(viewModel, definition);

    // Selects the registry used for both dialog lookup and template lookup.
    private static GeneratedViewRegistry ViewsFor(bool navigation) => navigation ? s_navigationViews : s_desktopViews;

    /// <summary>
    /// Resolves per-instance registrations before generated factories for the active mode.
    /// </summary>
    /// <param name="model">The view model instance to resolve.</param>
    /// <returns>The matching definition, or null when there is no mapping.</returns>
    protected virtual ViewDefinition? FindView(object model)
    {
        var modelType = model.GetType();
        var navigation = UseSinglePageNavigation;
        if (TryLocate(modelType, out var view) && (view.TypeDerivesFrom<IView>() ||
                                                   (navigation ? view.TypeDerivesFrom<UserControl>() : view.TypeDerivesFrom<Window>())))
        {
            return view;
        }
        return ViewsFor(navigation).Locate(modelType);
    }

    /// <inheritdoc />
    /// <remarks>Per-instance registrations come before the generated desktop window.</remarks>
    public override ViewDefinition? LocateNavigationWindow(INavigationHistory navigation) =>
        base.LocateNavigationWindow(navigation) ??
        (s_desktopViews.Locate(navigation.GetType()) is { } window && window.TypeDerivesFrom<Window>() ? window : null);

    /// <inheritdoc />
    public override ViewDefinition Locate(object viewModel)
    {
        var type = viewModel.GetType();
        var navigation = UseSinglePageNavigation;
        return FindView(viewModel) ??
               throw GeneratedViewRegistry.MissingMapping(
                   type,
                   ViewNamingConvention.GetViewName(type.FullName!),
                   navigation ? " in navigation mode" : " in desktop mode");
    }

    /// <inheritdoc />
    public override bool Match(object? data) =>
        data is INotifyPropertyChanged && FindView(data) is { } view &&
        view.TypeDerivesFrom<Control>() && !view.TypeDerivesFrom<TopLevel>();

    /// <inheritdoc />
    public override Control Build(object? data)
    {
        if (data is not null && FindView(data) is { } view)
        {
            return (Control)view.Create();
        }
        var viewName = data is null ? string.Empty : ViewNamingConvention.GetViewName(data.GetType().FullName!);
        return new TextBlock
        {
            Text = "Not Found: " + viewName
        };
    }
}
