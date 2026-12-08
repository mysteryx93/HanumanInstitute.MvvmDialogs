namespace MauiGallery.Views;

public class GallerySectionTemplateSelector : DataTemplateSelector
{
        protected override DataTemplate OnSelectTemplate(object item, BindableObject container) =>
        ((GallerySection)item).Template;
}
