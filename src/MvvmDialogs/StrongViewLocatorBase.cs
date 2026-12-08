namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Strongly-typed View Locator that does not rely on reflection.
/// </summary>
public abstract class StrongViewLocatorBase : IViewLocator
{
    /// <summary>
    /// The list of registered ViewModel-View combinations.
    /// </summary>
    protected readonly Dictionary<Type, ViewDefinition> Registrations = new();

    /// <summary>
    /// Registers a custom implementation of the shared view contract.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TView">The view type to create.</typeparam>
    public void RegisterCustom<TViewModel, TView>()
        where TViewModel : INotifyPropertyChanged
        where TView : IView, new() =>
        Register<TViewModel>(new(typeof(TView), static () => new TView()));

    /// <summary>
    /// Registers a factory for a custom view on this instance.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TView">The view type to create.</typeparam>
    /// <param name="factory">Creates a new custom view for each use.</param>
    public void RegisterCustom<TViewModel, TView>(Func<TView> factory)
        where TViewModel : INotifyPropertyChanged
        where TView : class, IView =>
        Register<TViewModel>(new(typeof(TView), factory ?? throw new ArgumentNullException(nameof(factory))));

    /// <summary>
    /// Registers the default view for a view model type.
    /// </summary>
    /// <param name="viewDef">The view definition, including its type and how to create one.</param>
    /// <typeparam name="TViewModel">The type of view model to register.</typeparam>
    protected void Register<TViewModel>(ViewDefinition viewDef)
        where TViewModel : INotifyPropertyChanged
    {
        Registrations.Add(typeof(TViewModel), viewDef);
    }

    /// <inheritdoc />
    public virtual ViewDefinition Locate(object viewModel)
    {
        if (TryLocate(viewModel.GetType(), out var view))
        {
            return view;
        }
        var message = $"No view was registered for view model {viewModel.GetType().FullName}.";
        const string ErrorInfo = "This project uses a StrongViewLocator, which requires manually registering all ViewModel-View combinations.";
        throw new TypeLoadException(message + Environment.NewLine + ErrorInfo);
    }

    /// <summary>
    /// Finds the registered view for the exact view model type.
    /// </summary>
    /// <param name="viewModelType">The exact view model type to look up.</param>
    /// <param name="view">The matching definition if one is registered.</param>
    /// <returns>True if the locator found a registration.</returns>
    protected virtual bool TryLocate(Type viewModelType, out ViewDefinition view) =>
        Registrations.TryGetValue(viewModelType, out view);

    /// <inheritdoc />
    public virtual object Create(object viewModel) =>
        Locate(viewModel).Create();
}
