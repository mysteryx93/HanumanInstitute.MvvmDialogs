using System.Collections.Generic;
using System.Linq;

namespace HanumanInstitute.MvvmDialogs.Maui.Tests;

public class NavigationPresenterTests
{
    [Fact]
    public void Display_FirstPage_OnlyCurrentPageAcceptsInput()
    {
        var presenter = new NavigationPresenter();
        var page = new Button();

        presenter.Display(page);

        Assert.Same(page, Assert.Single(InputTargets(presenter)).Content);
    }

    [Fact]
    public void Display_PageCleared_NoSlotInterceptsInput()
    {
        var presenter = new NavigationPresenter();
        presenter.Display(new Button());

        presenter.Display(null);

        Assert.Empty(InputTargets(presenter));
    }

    private static IEnumerable<ContentView> InputTargets(NavigationPresenter presenter) =>
        ((Layout)presenter.Content).OfType<ContentView>().Where(x => x.IsVisible && !x.InputTransparent);
}
