using System.Windows.Controls;

namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class ViewLocatorTests
{
    [Fact]
    public void Locate_ByConvention_AcceptsWindowAndRejectsEmbeddedControl()
    {
        var locator = new ViewLocatorBase();

        var window = locator.Locate(new EditorViewModel());
        Action locatePanel = () => locator.Locate(new PanelViewModel());

        Assert.Equal(typeof(EditorView), window.ViewType);
        Assert.Throws<TypeLoadException>(locatePanel);
    }

    [Fact]
    public async Task ShowAsync_EmbeddedControlMapping_RejectsWindowPresentation()
    {
        var locator = new StrongViewLocator();
        locator.Register<PanelViewModel, UserControl>();
        var manager = new DialogManager(locator, dispatcher: Dispatcher.CurrentDispatcher);

        Func<Task> show = () => manager.ShowAsync(null, new PanelViewModel());

        await Assert.ThrowsAsync<TypeLoadException>(show);
    }

    private class EditorViewModel : FakeWindowOwner;
    private class EditorView : Window;
    private class PanelViewModel : FakeWindowOwner;
    private class PanelView : UserControl;
}
