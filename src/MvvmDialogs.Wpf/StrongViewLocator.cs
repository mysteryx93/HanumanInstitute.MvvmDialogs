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
            Register<TViewModel>(
                new(typeof(TView), () => new TView()));

        /// <summary>
        /// Registers a window for a WPF dialog.
        /// </summary>
        /// <typeparam name="TViewModel">The view model type to register.</typeparam>
        /// <typeparam name="TWindow">The window type to create.</typeparam>
        public void RegisterWindow<TViewModel, TWindow>()
            where TViewModel : INotifyPropertyChanged
            where TWindow : Window, new() =>
            Register<TViewModel, TWindow>();
    }
}
