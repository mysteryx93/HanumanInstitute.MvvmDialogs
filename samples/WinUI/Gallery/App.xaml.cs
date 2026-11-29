using Microsoft.Extensions.DependencyInjection;
using WinUIGallery.ViewModels;

namespace WinUIGallery;

/// <summary>
/// Composes the dialog service and opens the first gallery window.
/// </summary>
public partial class App : Application
{
    private readonly IDialogService _dialogs;

    public App()
    {
        InitializeComponent();
        var locator = new GeneratedViewLocator();
        var services = new ServiceCollection()
            .AddSingleton<IDialogService>(provider => new DialogService(
                new DialogManager(locator),
                provider.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<DialogsTabViewModel>()
            .AddTransient<FileDialogsTabViewModel>()
            .AddTransient<PromptsTabViewModel>()
            .AddTransient<ModalDialogViewModel>()
            .AddTransient<ChildViewModel>()
            .BuildServiceProvider();
        _dialogs = services.GetRequiredService<IDialogService>();
    }

        protected override void OnLaunched(LaunchActivatedEventArgs args) =>
        _dialogs.Show(null, _dialogs.CreateViewModel<MainViewModel>());
}
