namespace HanumanInstitute.MvvmDialogs.Maui.Tests;

public class ViewLocatorTests
{
    [Fact]
    public void Locate_ByConvention_RequiresAViewForPageContent()
    {
        var locator = new ViewLocatorBase();

        var view = locator.Locate(new EditorViewModel());
        Action locatePage = () => locator.Locate(new SettingsViewModel());

        Assert.Equal(typeof(EditorView), view.ViewType);
        Assert.Throws<TypeLoadException>(locatePage);
    }

    [Fact]
    public void SelectTemplate_ChangingLocator_ReplacesCachedFactoryForSameViewType()
    {
        var model = new FakeDialogModel();
        var container = new ContentView();
        var selector = new ViewLocatorTemplateSelector { ViewLocator = CreateLocator("first") };
        var original = selector.SelectTemplate(model, container);
        Assert.Equal("first", Assert.IsType<Label>(original.CreateContent()).Text);

        selector.ViewLocator = CreateLocator("second");
        var replacement = selector.SelectTemplate(model, container);

        Assert.Equal("second", Assert.IsType<Label>(replacement.CreateContent()).Text);
        Assert.Same(replacement, selector.SelectTemplate(new FakeDialogModel(), container));
    }

    [Fact]
    public void BindingContext_RecycledPresenter_UpdatesModelThenClearsUnmappedContent()
    {
        var first = new FakeDialogModel();
        var second = new FakeDialogModel();
        var presenter = new ViewLocatorPresenter { ViewLocator = CreateLocator("editor"), BindingContext = first };
        Assert.Same(first, presenter.Content.BindingContext);

        presenter.BindingContext = second;
        Assert.Same(second, presenter.Content.BindingContext);
        presenter.BindingContext = new object();

        Assert.Null(presenter.Content);
    }

    private static StrongViewLocator CreateLocator(string text)
    {
        var locator = new StrongViewLocator();
        locator.Register<FakeDialogModel, Label>(() => new Label { Text = text });
        return locator;
    }

    private class EditorViewModel : FakeDialogModel;
    private class EditorView : ContentView;
    private class SettingsViewModel : FakeDialogModel;
    private class SettingsView : ContentPage;
}
