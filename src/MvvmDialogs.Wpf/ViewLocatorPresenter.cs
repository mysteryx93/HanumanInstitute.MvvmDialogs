namespace HanumanInstitute.MvvmDialogs.Wpf
{
    /// <summary>
    /// Hosts the view that the locator creates for the current data context.
    /// </summary>
    public class ViewLocatorPresenter : ContentControl
    {
        /// <summary>
        /// Identifies the locator used to resolve the current item's view.
        /// </summary>
        public static readonly DependencyProperty ViewLocatorProperty = DependencyProperty.Register(
            nameof(ViewLocator),
            typeof(IViewLocator),
            typeof(ViewLocatorPresenter),
            new PropertyMetadata(null, static (sender, _) => ((ViewLocatorPresenter)sender).RefreshContent()));

        /// <summary>
        /// Gets or sets the locator that creates the view for the current item.
        /// </summary>
        public IViewLocator? ViewLocator
        {
            get => (IViewLocator?)GetValue(ViewLocatorProperty);
            set => SetValue(ViewLocatorProperty, value);
        }

        /// <summary>
        /// Updates the hosted view when the template is bound to another item.
        /// </summary>
        public ViewLocatorPresenter() => DataContextChanged += (_, _) => RefreshContent();

        // Resolves the view definition shared by template selection and presentation.
        // The locator configured for the app or control.
        // The item to display.
        // The mapped content view definition, or null if none is available. Windows are not content views.
        internal static ViewDefinition? LocateContentView(IViewLocator? locator, object? item)
        {
            if (item is null || locator is null)
            {
                return null;
            }

            try
            {
                var definition = locator.Locate(item);
                return definition.TypeDerivesFrom<FrameworkElement>() && !definition.TypeDerivesFrom<Window>() ? definition : null;
            }
            catch (TypeLoadException)
            {
                return null;
            }
        }

        // Replaces content when a recycled template receives a new model.
        private void RefreshContent()
        {
            var item = DataContext;
            if (LocateContentView(ViewLocator, item) is { } definition)
            {
                var view = (FrameworkElement)definition.Create();
                view.DataContext = item;
                Content = view;
                return;
            }
            Content = item;
        }
    }
}
