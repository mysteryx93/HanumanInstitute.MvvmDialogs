namespace HanumanInstitute.MvvmDialogs.WinUI.Tests;

public partial class ViewLocatorTests
{
    [Fact]
    public void Locate_PageAndPopup_ResolvesEachWithoutCreatingControls()
    {
        var locator = new StrongViewLocator();
        locator.Register<FakeDialogModel, Grid>(() => throw new InvalidOperationException());
        locator.Register<PromptModel, ContentDialog>();

        var page = locator.Locate(new FakeDialogModel());
        var popup = locator.Locate(new PromptModel());

        Assert.Equal(typeof(Grid), page.ViewType);
        Assert.Equal(typeof(ContentDialog), popup.ViewType);
    }

    [Fact]
    public void Locate_ByConvention_AcceptsContentAndRejectsWindowsAsPages()
    {
        var locator = new ViewLocatorBase();

        var page = locator.Locate(new EditorViewModel());
        Action locateWindow = () => locator.Locate(new ShellViewModel());

        Assert.Equal(typeof(EditorView), page.ViewType);
        Assert.Throws<TypeLoadException>(locateWindow);
    }

    [Fact]
    public void UsesNavigationTransition_ContentDialogUsesNativePresentation_RegularPageUsesTransition()
    {
        var locator = new StrongViewLocator();
        locator.Register<FakeDialogModel, Grid>();
        locator.Register<PromptModel, ContentDialog>();
        var page = new ViewNavigationWrapper();
        var model = new FakeDialogModel();
        var prompt = new PromptModel();

        page.Initialize(model, locator.Locate(model));
        Assert.True(page.UsesNavigationTransition);
        page.Initialize(prompt, locator.Locate(prompt));

        Assert.False(page.UsesNavigationTransition);
    }

    private partial class PromptModel : FakeDialogModel;
    private partial class EditorViewModel : FakeDialogModel;
    private partial class EditorView : UserControl;
    private partial class ShellViewModel : FakeDialogModel;
    private class ShellView : Window;
}
