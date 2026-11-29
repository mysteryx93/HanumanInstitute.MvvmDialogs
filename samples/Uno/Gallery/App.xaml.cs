using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Primitives.Concurrency;
using UnoGallery.ViewModels;

namespace UnoGallery;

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
            .AddSingleton<IDialogService>(provider =>
            {
                var factory = new DialogFactory();
#if !WINDOWS
                // Android document providers can mark unknown script extensions as generic binary files.
                factory.RegisterFileTypes(
                    new FileTypeRegistration(
                        "vpy",
                        mimeType: OperatingSystem.IsAndroid() ? "application/octet-stream" : "text/x-vapoursynth",
                        appleType: "org.hanumaninstitute.mvvmdialogs.vapoursynth-script"));
#endif
                return new DialogService(new DialogManager(locator, factory), provider.GetService);
            })
            .AddTransient<MainViewModel>()
            .AddTransient<DialogsTabViewModel>()
            .AddTransient<FileDialogsTabViewModel>()
            .AddTransient<PromptsTabViewModel>()
            .AddTransient<ModalDialogViewModel>()
            .AddTransient<ChildViewModel>()
            .BuildServiceProvider();
        _dialogs = services.GetRequiredService<IDialogService>();
    }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        if (SynchronizationContext.Current is { } uiContext)
        {
            RxSchedulers.MainThreadScheduler = new SynchronizationContextSequencer(uiContext);
        }

        _dialogs.Show(null, _dialogs.CreateViewModel<MainViewModel>());
    }
}
