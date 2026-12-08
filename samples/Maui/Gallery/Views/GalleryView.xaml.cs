using MauiGallery.ViewModels;

namespace MauiGallery.Views;

public partial class GalleryView : ContentView
{
    public GalleryView() => InitializeComponent();

        protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        GallerySection[] sections = BindingContext is MainViewModel model
            ?
            [
                CreateSection("Dialogs", model.Dialogs, "DialogsContent"),
                CreateSection("File dialogs", model.FileDialogs, "FileDialogsContent"),
                CreateSection("Prompts", model.Prompts, "PromptsContent"),
                CreateSection("Selection", model.Selection, "SelectionContent")
            ]
            : [];
        Sections.ItemsSource = sections;
        Sections.SelectedItem = sections.Length == 0 ? null : sections[0];
    }

    // Associate the section with the template declared in the view.
    private GallerySection CreateSection(string title, object model, string resource) =>
        new(title, model, (DataTemplate)Resources[resource]);
}
