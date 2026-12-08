using Avalonia.Interactivity;
using HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

namespace AvaloniaGallery.Views;

public partial class GalleryNavigationHost : UserControl, INavigationHost
{
    public GalleryNavigationHost() => InitializeComponent();
    public NavigationPresenter NavigationPresenter => PagePresenter;

    public async void GoBack(object? sender, RoutedEventArgs e) =>
        await ((INavigationManager)DataContext!).GoBackAsync();
}
