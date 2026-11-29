namespace MauiGallery.Views;

/// <summary>
/// Associates a gallery heading with its example and view template.
/// </summary>
public record GallerySection(string Title, object Model, DataTemplate Template);
