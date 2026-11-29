namespace HanumanInstitute.MvvmDialogs.Maui;

/// <summary>
/// Registers MAUI content views, windows and custom views without reflection.
/// </summary>
public class StrongViewLocator : StrongViewLocatorBase
{
    /// <summary>
    /// Registers a MAUI content view type for its view model.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TView">The view type to create.</typeparam>
    public void Register<TViewModel, TView>()
        where TViewModel : INotifyPropertyChanged
        where TView : View, new() =>
        Register<TViewModel>(new ViewDefinition(typeof(TView), static () => new TView()));

    /// <summary>
    /// Registers a MAUI window to open as an independent root for its view model.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    public void RegisterWindow<TViewModel, TWindow>()
        where TViewModel : INotifyPropertyChanged
        where TWindow : Window, new() =>
        Register<TViewModel>(new ViewDefinition(typeof(TWindow), static () => new TWindow()));
}
