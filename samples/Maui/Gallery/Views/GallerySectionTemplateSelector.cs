namespace MauiGallery.Views;

/// <summary>
/// Selects the view template declared for a gallery section.
/// </summary>
public class GallerySectionTemplateSelector : DataTemplateSelector
{
        protected override DataTemplate OnSelectTemplate(object item, BindableObject container) =>
        ((GallerySection)item).Template;
}
