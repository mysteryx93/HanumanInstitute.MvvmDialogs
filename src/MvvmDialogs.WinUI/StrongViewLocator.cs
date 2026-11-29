#if MVVMDIALOGS_UNO
namespace HanumanInstitute.MvvmDialogs.Uno;
#else
namespace HanumanInstitute.MvvmDialogs.WinUI;
#endif

/// <summary>
/// Registers WinUI content views, windows and custom views without reflection.
/// </summary>
public class StrongViewLocator : StrongViewLocatorBase
{
    /// <summary>
    /// Registers a WinUI content view type for its view model.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TView">The view type to create.</typeparam>
    public void Register<TViewModel, TView>()
        where TViewModel : INotifyPropertyChanged
        where TView : FrameworkElement, new() =>
        Register<TViewModel>(new ViewDefinition(typeof(TView), static () => new TView()));

    /// <summary>
    /// Registers a WinUI window to open as an independent root for its view model.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    public void RegisterWindow<TViewModel, TWindow>()
        where TViewModel : INotifyPropertyChanged
        where TWindow : Window, new() =>
        Register<TViewModel>(new ViewDefinition(typeof(TWindow), static () => new TWindow()));
}
