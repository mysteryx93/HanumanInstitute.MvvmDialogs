namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Presents pages directly through a navigation's page stack, without registering them with the dialog manager.
/// </summary>
public static class NavigationManagerExtensions
{
    /// <summary>
    /// Creates a page in the navigation, which confirms closure through the navigation's dialog manager.
    /// </summary>
    /// <param name="navigation">The navigation that presents the page.</param>
    /// <returns>The uninitialized page.</returns>
    public static ViewNavigationWrapper CreateWrapper(this NavigationManager navigation) => new(navigation);

    /// <summary>
    /// Shows a page without waiting for its transition.
    /// </summary>
    /// <param name="navigation">The navigation that presents the page.</param>
    /// <param name="viewModel">The view model of the page.</param>
    /// <param name="definition">The page's view definition.</param>
    public static void Show(this NavigationManager navigation, INotifyPropertyChanged viewModel, ViewDefinition definition) =>
        navigation.Stack.Show(CreatePage(navigation, viewModel, definition));

    /// <summary>
    /// Shows a modal page and waits until it closes.
    /// </summary>
    /// <param name="navigation">The navigation that presents the page.</param>
    /// <param name="viewModel">The view model of the page.</param>
    /// <param name="definition">The page's view definition.</param>
    /// <param name="ownerViewModel">The view model of the owner page.</param>
    /// <returns>A task that completes when the page closes.</returns>
    public static Task ShowDialogAsync(this NavigationManager navigation, INotifyPropertyChanged viewModel, ViewDefinition definition, INotifyPropertyChanged ownerViewModel) =>
        navigation.Stack.ShowDialogAsync(
            CreatePage(navigation, viewModel, definition),
            navigation.Stack.FindOpenView(ownerViewModel) ?? throw new InvalidOperationException("The dialog owner is not open."));

    /// <summary>
    /// Brings an open page in front of the navigation history.
    /// </summary>
    /// <param name="navigation">The navigation that presents the page.</param>
    /// <param name="viewModel">The view model of the page.</param>
    /// <returns>Whether the page is in front or its animation started.</returns>
    public static bool Activate(this NavigationManager navigation, INotifyPropertyChanged viewModel) => navigation.Stack.Activate(viewModel);

    /// <summary>
    /// Requests closure of a page.
    /// </summary>
    /// <param name="navigation">The navigation that presents the page.</param>
    /// <param name="viewModel">The view model of the page.</param>
    public static void Close(this NavigationManager navigation, INotifyPropertyChanged viewModel) => navigation.Stack.FindOpenView(viewModel)?.Close();

    /// <summary>
    /// Returns the view of an open page, creating it again if its cache released it.
    /// </summary>
    /// <param name="navigation">The navigation that presents the page.</param>
    /// <param name="viewModel">The view model of the page.</param>
    /// <returns>The view, or null when the view model has no open page.</returns>
    public static UserControl GetViewForViewModel(this NavigationManager navigation, INotifyPropertyChanged viewModel) =>
        ReferenceEquals(navigation.CurrentViewModel, viewModel) ? navigation.CurrentView : navigation.Stack.FindOpenView(viewModel)?.Realize();

    // Creates and initializes the page of a view model.
    private static ViewNavigationWrapper CreatePage(NavigationManager navigation, INotifyPropertyChanged viewModel, ViewDefinition definition)
    {
        var page = navigation.CreateWrapper();
        page.Initialize(viewModel, definition);
        return page;
    }
}
