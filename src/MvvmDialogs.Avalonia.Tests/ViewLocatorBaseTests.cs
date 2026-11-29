using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Templates;
using HanumanInstitute.MvvmDialogs.Avalonia.Tests.Mapped.Navigation;
using FirstViewModel = HanumanInstitute.MvvmDialogs.Avalonia.Tests.Views.FirstViewModel;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Verifies that Avalonia resolves conventional views at runtime.
/// </summary>
public class ViewLocatorBaseTests
{
    /// <summary>
    /// Opens a desktop window by convention through the default dialog service.
    /// </summary>
    [Fact]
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

    /// <summary>
    /// Selects the window for desktop and the user control for single-page navigation.
    /// </summary>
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

    /// <summary>
    /// Resolves a window from a referenced assembly using the app's namespace rule.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Locate_ConfiguredNamespace_ResolvesReferencedWindow(bool generated)
    {
        IViewLocator locator = generated
            ? new GeneratedViewLocator()
            : new ViewLocatorBase(typeof(ViewLocatorBaseTests).Assembly);
        var model = new NavigationRootViewModel();

        var view = locator.Locate(model);

        Assert.Equal(typeof(NavigationRootWindow), view.ViewType);
    }

    /// <summary>
    /// Resolves the mapped view in the app assembly for the active display mode.
    /// </summary>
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

    /// <summary>
    /// Rejects a conventional window when the app requires a navigation view.
    /// </summary>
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

    /// <summary>
    /// Leaves models with no embeddable view available to other templates.
    /// </summary>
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

    /// <summary>
    /// Embeds a custom-named control from the configured view assembly on desktop.
    /// </summary>
    [Fact]
    public async Task Build_DesktopContentWithCustomViewName_ResolvesTemplate()
    {
        await using var ui = new HeadlessSession(typeof(DesktopApplication));
        await ui.Run(() =>
        {
            var locator = new CustomViewLocator();
            var host = new ContentControl();
            host.DataTemplates.Add(locator);
            var model = new NavigationRootViewModel();

            var template = host.FindDataTemplate(model);

            Assert.Same(locator, template);
            Assert.IsType<NavigationRoot>(template.Build(model));
        });
    }

    /// <summary>
    /// Propagates a factory failure through the template entry point.
    /// </summary>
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

    /// <summary>
    /// Uses the custom type name in the assembly selected by the mapping.
    /// </summary>
    [Fact]
    public void Locate_OverriddenViewName_FindsViewInConfiguredAssembly()
    {
        var locator = new CustomViewLocator
        {
            ForceSinglePageNavigation = true
        };
        var model = new NavigationRootViewModel();

        var view = locator.Locate(model);

        Assert.Equal(typeof(NavigationRoot), view.ViewType);
    }

    private class CustomViewLocator() : ViewLocatorBase(typeof(ViewLocatorBaseTests).Assembly)
    {
                protected override string GetViewName(object viewModel) => typeof(NavigationRoot).FullName;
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
