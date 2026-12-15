#if MVVMDIALOGS_MAUI
namespace HanumanInstitute.MvvmDialogs.Maui;
#elif MVVMDIALOGS_WPF
namespace HanumanInstitute.MvvmDialogs.Wpf;
#else
namespace HanumanInstitute.MvvmDialogs.WinUI;
#endif

/// <summary>
/// Locates views registered by the compile-time view locator generator.
/// </summary>
public abstract class GeneratedViewLocatorBase : StrongViewLocator
{
    private static readonly GeneratedViewRegistry s_views = new();
#if !MVVMDIALOGS_WPF
    private static readonly GeneratedViewRegistry s_navigationWindows = new();
#endif

    /// <summary>
    /// Registers a mapping emitted by the view locator generator.
    /// </summary>
    /// <param name="viewModel">The exact view model type to register.</param>
    /// <param name="definition">The view type and its factory.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void RegisterGenerated(Type viewModel, ViewDefinition definition) => s_views.Register(viewModel, definition);

#if !MVVMDIALOGS_WPF
    /// <summary>
    /// Registers the custom window of a navigation model emitted by the view locator generator.
    /// </summary>
    /// <param name="navigation">The exact navigation model type to register.</param>
    /// <param name="definition">The window type and its factory.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void RegisterGeneratedWindow(Type navigation, ViewDefinition definition) => s_navigationWindows.Register(navigation, definition);

    /// <inheritdoc />
    /// <remarks>Per-instance registrations come before the generated window.</remarks>
    public override ViewDefinition? LocateNavigationWindow(INavigationHistory navigation) =>
        base.LocateNavigationWindow(navigation) ?? s_navigationWindows.Locate(navigation.GetType());
#endif

    /// <summary>
    /// Resolves per-instance registrations before generated view factories.
    /// </summary>
    /// <param name="model">The view model instance to resolve.</param>
    /// <returns>The matching definition, or null when there is no mapping.</returns>
    protected virtual ViewDefinition? FindView(object model) =>
        TryLocate(model.GetType(), out var view) ? view : s_views.Locate(model.GetType());

    /// <inheritdoc />
    public override ViewDefinition Locate(object viewModel) => FindView(viewModel) ??
                                                               throw GeneratedViewRegistry.MissingMapping(
                                                                   viewModel.GetType(),
                                                                   ViewNamingConvention.GetViewName(viewModel.GetType().FullName!));
}
