using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Templates;
using HanumanInstitute.MvvmDialogs.Avalonia.Tests.Mapped;
using FirstViewModel = HanumanInstitute.MvvmDialogs.Avalonia.Tests.Views.FirstViewModel;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Verifies that Avalonia resolves conventional views at runtime.
/// </summary>
public class ViewLocatorBaseTests
{
    [Trait("Category", "Integration")]
    [Fact(Explicit = true)]
    public async Task Show_StandaloneDesktopView_UsesRuntimeMapping()
    {
        await using var ui = new HeadlessSession(typeof(DesktopApplication));
        await ui.Run(() =>
        {
            var dialogs = new DialogService();
            var model = new DesktopOnlyViewModel();

            dialogs.Show(null, model);

            var window = dialogs.DialogManager.GetMainWindow();
            try
            {
                Assert.IsType<DesktopOnlyView>(window?.RefObj);
            }
            finally
            {
                window?.Close();
            }
        });
    }

    [Theory]
    [InlineData(false, typeof(FirstWindow))]
    [InlineData(true, typeof(FirstView))]
    public void Locate_PairedViews_UsesDisplayMode(bool navigation, Type expected)
    {
        var locator = new ViewLocatorBase
        {
            ForceSinglePageNavigation = navigation
        };
        var model = new FirstViewModel();

        var view = locator.Locate(model);

        Assert.Equal(expected, view.ViewType);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Locate_ConfiguredNamespace_ResolvesReferencedWindow(bool generated)
    {
        IViewLocator locator = generated
            ? new GeneratedViewLocator()
            : new ViewLocatorBase(typeof(ViewLocatorBaseTests).Assembly);
        var model = new WindowViewModel();

        var view = locator.Locate(model);

        Assert.Equal(typeof(Window), view.ViewType);
    }

    [Theory]
    [InlineData(false, typeof(FirstWindow))]
    [InlineData(true, typeof(FirstView))]
    public void Locate_ConfiguredNamespace_UsesDisplayMode(bool navigation, Type expected)
    {
        var locator = new ViewLocatorBase(typeof(ViewLocatorBaseTests).Assembly)
        {
            ForceSinglePageNavigation = navigation
        };
        var model = new Mapped.Navigation.FirstViewModel();

        var view = locator.Locate(model);

        Assert.Equal(expected, view.ViewType);
    }

    [Fact]
    public void Locate_WindowOnlyInNavigation_ThrowsTypeLoadException()
    {
        var locator = new ViewLocatorBase
        {
            ForceSinglePageNavigation = true
        };
        var model = new DesktopOnlyViewModel();

        var act = () => { locator.Locate(model); };

        Assert.ThrowsAny<TypeLoadException>(act);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Match_ModelWithoutEmbeddableView_ReturnsFalse(bool navigation)
    {
        var locator = new ViewLocatorBase
        {
            ForceSinglePageNavigation = navigation
        };
        var model = new DesktopOnlyViewModel();

        var matched = locator.Match(model);

        Assert.False(matched);
    }

    [Trait("Category", "Integration")]
    [Fact(Explicit = true)]
    public async Task Build_DesktopContentWithCustomViewName_ResolvesTemplate()
    {
        await using var ui = new HeadlessSession(typeof(DesktopApplication));
        await ui.Run(() =>
        {
            var locator = new CustomViewLocator();
            var host = new ContentControl();
            host.DataTemplates.Add(locator);
            var model = new WindowViewModel();

            var template = host.FindDataTemplate(model);

            Assert.Same(locator, template);
            Assert.IsType<UserControl>(template.Build(model));
        });
    }

    [Fact]
    public void Build_FactoryThrowsTypeLoadException_PropagatesFailure()
    {
        var failure = new TypeLoadException("Missing view dependency");
        var locator = new FailingViewLocator(failure)
        {
            ForceSinglePageNavigation = true
        };
        var model = new FirstViewModel();

        var act = () => locator.Build(model);

        Assert.Same(failure, Assert.Throws<TypeLoadException>(act));
    }

    [Fact]
    public void Locate_OverriddenViewName_FindsViewInConfiguredAssembly()
    {
        var locator = new CustomViewLocator
        {
            ForceSinglePageNavigation = true
        };
        var model = new WindowViewModel();

        var view = locator.Locate(model);

        Assert.Equal(typeof(UserControl), view.ViewType);
    }

    private class CustomViewLocator() : ViewLocatorBase(typeof(ViewLocatorBaseTests).Assembly)
    {
                protected override string GetViewName(object viewModel) => typeof(UserControl).FullName!;
    }

    private class FailingViewLocator(Exception failure) : ViewLocatorBase
    {
                protected override object CreateViewInstance(Type viewType) => throw failure;
    }

    private class DesktopOnlyViewModel : ReactiveObject;

    private class DesktopOnlyView : Window;

    private class DesktopApplication : Application
    {
        // Configures the headless desktop host for the dialog service.
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<DesktopApplication>().UseHeadless(new());

                public override void RegisterServices()
        {
            ApplicationLifetime = new ClassicDesktopStyleApplicationLifetime();
            base.RegisterServices();
        }
    }
}
