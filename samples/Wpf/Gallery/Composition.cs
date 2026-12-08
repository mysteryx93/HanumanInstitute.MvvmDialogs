using System.Windows.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Splat;
using WpfGallery.ViewModels;

namespace WpfGallery;

public static class Composition
{
    public static IDependencyResolver Configure()
    {
        var services = AppLocator.GetLocator();
        var design = DesignerProperties.GetIsInDesignMode(new DependencyObject());
        var app = Application.Current;

        services.RegisterLazySingleton(() =>
        {
            if (design)
            {
                return NullLoggerFactory.Instance;
            }

            var factory = LoggerFactory.Create(x => x.AddDebug());
            if (app != null)
            {
                app.Exit += (_, _) => factory.Dispose();
            }
            return factory;
        });
        services.RegisterLazySingleton(() => services.GetService<ILoggerFactory>()!.CreateLogger<DialogManager>());
        services.RegisterLazySingleton<IDialogService>(() =>
        {
            var manager = new DialogManager(
                viewLocator: new GeneratedViewLocator(),
                logger: services.GetService<ILogger<DialogManager>>(),
                dispatcher: design ? Dispatcher.CurrentDispatcher : null);
            return new DialogService(manager, services.GetService);
        });
        SplatRegistrations.Register<MainViewModel>();
        SplatRegistrations.Register<DialogsTabViewModel>();
        SplatRegistrations.Register<FileDialogsTabViewModel>();
        SplatRegistrations.Register<PromptsTabViewModel>();
        SplatRegistrations.Register<ChildViewModel>();
        SplatRegistrations.Register<ModalDialogViewModel>();
        SplatRegistrations.SetupIOC(services);
        return services;
    }
}
