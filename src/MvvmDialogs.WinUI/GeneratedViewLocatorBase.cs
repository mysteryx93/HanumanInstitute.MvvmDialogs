#if MVVMDIALOGS_UNO
namespace HanumanInstitute.MvvmDialogs.Uno;
#elif MVVMDIALOGS_MAUI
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

    /// <summary>
    /// Registers a mapping emitted by the view locator generator.
    /// </summary>
    /// <param name="viewModel">The exact view model type to register.</param>
    /// <param name="definition">The view type and its factory.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void RegisterGenerated(Type viewModel, ViewDefinition definition) => s_views.Register(viewModel, definition);

    // Resolves per-instance registrations before generated view factories.
    // The view model instance to resolve.
    // The matching definition, or null when there is no mapping.
    protected virtual ViewDefinition? FindView(object model) =>
        TryLocate(model.GetType(), out var view) ? view : s_views.Locate(model.GetType());

    /// <inheritdoc />
    public override ViewDefinition Locate(object viewModel) => FindView(viewModel) ??
                                                               throw GeneratedViewRegistry.MissingMapping(
                                                                   viewModel.GetType(),
                                                                   DesktopViewNamingConvention.GetViewName(viewModel.GetType().FullName!));
}
