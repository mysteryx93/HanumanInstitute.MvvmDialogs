namespace HanumanInstitute.MvvmDialogs.Wpf
{
    /// <summary>
    /// Strongly-typed View Locator that does not rely on reflection.
    /// </summary>
    public class StrongViewLocator : StrongViewLocatorBase
    {
        /// <summary>
        /// Registers specified views as being associated with specified view model type.
        /// </summary>
        /// <typeparam name="TViewModel">The type of view model to register.</typeparam>
        /// <typeparam name="TView">The view type to associate with the view model.</typeparam>
        public void Register<TViewModel, TView>()
            where TViewModel : INotifyPropertyChanged
            where TView : Control, new() =>
            Register<TViewModel, TView>(static () => new TView());

        /// <summary>
        /// Maps a view model to a control created by a factory.
        /// </summary>
        /// <typeparam name="TViewModel">The view model type to register.</typeparam>
        /// <typeparam name="TView">The control type to create.</typeparam>
        /// <param name="factory">Creates a new control for each request.</param>
        public void Register<TViewModel, TView>(Func<TView> factory)
            where TViewModel : INotifyPropertyChanged
            where TView : Control =>
            Register<TViewModel>(new(typeof(TView), factory ?? throw new ArgumentNullException(nameof(factory))));

        /// <summary>
        /// Registers a window for a WPF dialog.
        /// </summary>
        /// <typeparam name="TViewModel">The view model type to register.</typeparam>
        /// <typeparam name="TWindow">The window type to create.</typeparam>
        public void RegisterWindow<TViewModel, TWindow>()
            where TViewModel : INotifyPropertyChanged
            where TWindow : Window, new() =>
            Register<TViewModel, TWindow>();

        /// <summary>
        /// Registers a factory for a WPF dialog window.
        /// </summary>
        /// <typeparam name="TViewModel">The view model type to register.</typeparam>
        /// <typeparam name="TWindow">The window type to create.</typeparam>
        /// <param name="factory">Creates a new window for each request.</param>
        public void RegisterWindow<TViewModel, TWindow>(Func<TWindow> factory)
            where TViewModel : INotifyPropertyChanged
            where TWindow : Window =>
            Register<TViewModel, TWindow>(factory);
    }
}
