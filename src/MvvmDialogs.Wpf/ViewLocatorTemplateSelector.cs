namespace HanumanInstitute.MvvmDialogs.Wpf
{
    /// <summary>
    /// Selects a shared data template for items that map to embeddable views.
    /// </summary>
    public class ViewLocatorTemplateSelector : DataTemplateSelector
    {
        /// <summary>
        /// Gets or sets the locator used to resolve item views.
        /// </summary>
        public IViewLocator? ViewLocator { get; set; }

        /// <summary>
        /// Gets or sets the template that hosts the located view.
        /// </summary>
        public DataTemplate? Template { get; set; }

        // Selects the shared template for an item with a mapped content view.
        // The item to display.
        // The element that hosts the item.
        // The shared template, or null to use the control's default presentation.
        /// <inheritdoc />
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container) =>
            Template is { } template && ViewLocatorPresenter.LocateContentView(ViewLocator, item).HasValue ? template : null;
    }
}
