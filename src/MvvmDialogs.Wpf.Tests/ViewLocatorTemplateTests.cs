using System.Windows.Controls;

namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

[Collection(nameof(WpfCollection))]
[Trait("Category", "Integration")]
public class ViewLocatorTemplateTests(WpfSession session)
{
    [Fact(Explicit = true)]
    public Task SelectTemplate_WithMixedMappings_UsesTemplateForContentOnly() => session.RunAsync(() =>
    {
        var template = new DataTemplate();
        var selector = new ViewLocatorTemplateSelector { ViewLocator = CreateLocator(), Template = template };
        var host = new ContentControl();

        Assert.Same(template, selector.SelectTemplate(new PanelViewModel(), host));
        Assert.Null(selector.SelectTemplate(new WindowViewModel(), host));
        Assert.Null(selector.SelectTemplate(new UnmappedViewModel(), host));
    });

    [Fact(Explicit = true)]
    public Task Presenter_DataContextChanges_UpdatesHostedView() => session.RunAsync(() =>
    {
        var first = new PanelViewModel();
        var second = new PanelViewModel();
        var presenter = new ViewLocatorPresenter { ViewLocator = CreateLocator(), DataContext = first };
        Assert.Same(first, Assert.IsType<PanelView>(presenter.Content).DataContext);

        presenter.DataContext = second;

        Assert.Same(second, Assert.IsType<PanelView>(presenter.Content).DataContext);
    });

    [Fact(Explicit = true)]
    public Task Create_FactoryRegistrations_CreateConfiguredControlAndWindow() => session.RunAsync(() =>
    {
        var locator = new StrongViewLocator();
        locator.Register<PanelViewModel, Control>(() => new PanelView { Content = "Details" });
        locator.RegisterWindow<WindowViewModel, Window>(() => new Window { Title = "Edit" });

        var panel = locator.Create(new PanelViewModel());
        var window = locator.Create(new WindowViewModel());

        Assert.Equal("Details", Assert.IsType<PanelView>(panel).Content);
        Assert.Equal("Edit", Assert.IsType<Window>(window).Title);
    });

    private static StrongViewLocator CreateLocator()
    {
        var locator = new StrongViewLocator();
        locator.Register<PanelViewModel, PanelView>();
        locator.RegisterWindow<WindowViewModel, Window>();
        return locator;
    }

    private class PanelView : UserControl;

    private class TestViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
    }

    private class PanelViewModel : TestViewModel;
    private class WindowViewModel : TestViewModel;
    private class UnmappedViewModel : TestViewModel;
}
