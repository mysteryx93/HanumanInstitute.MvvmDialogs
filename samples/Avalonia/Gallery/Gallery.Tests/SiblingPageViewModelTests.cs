using MvvmDialogs.Samples;
using ReactiveUI.Builder;

namespace AvaloniaGallery.Tests;

/// <summary>
/// Checks how a folder chooses a destination in its own window's history.
/// </summary>
public class SiblingPageViewModelTests
{
    private readonly Mock<IDialogService> _dialogs = new();
    private readonly Mock<INavigationHistory> _navigation = new();
    private readonly SiblingPageViewModel _inbox;

    public SiblingPageViewModelTests()
    {
        RxAppBuilder.CreateReactiveUIBuilder().WithCoreServices().BuildApp();
        _inbox = new SiblingPageViewModel(_dialogs.Object);
        _dialogs.Setup(x => x.GetNavigation(_inbox)).Returns(_navigation.Object);
    }

    [Theory]
    [InlineData(false, NavigationAction.Push)]
    [InlineData(true, NavigationAction.Replace)]
    public async Task ShowPage_OpenFolder_ReusesItsModel(bool replace, NavigationAction action)
    {
        var drafts = new SiblingPageViewModel(_dialogs.Object, "Drafts");
        _navigation.SetupGet(x => x.History).Returns([drafts, _inbox]);
        _inbox.ReplaceCurrent = replace;

        await _inbox.ShowPageCommand.Execute("Drafts").ToTask(TestContext.Current.CancellationToken);

        _dialogs.Verify(x => x.Show(_inbox, drafts, action), Times.Once);
    }

    [Fact]
    public async Task ShowPage_FolderRemovedFromHistory_OpensFreshModel()
    {
        var drafts = new SiblingPageViewModel(_dialogs.Object, "Drafts") { Note = "Old note" };
        var history = new List<INotifyPropertyChanged> { drafts, _inbox };
        _navigation.SetupGet(x => x.History).Returns(history);
        await _inbox.ShowPageCommand.Execute("Drafts").ToTask(TestContext.Current.CancellationToken);
        history.Remove(drafts);

        await _inbox.ShowPageCommand.Execute("Drafts").ToTask(TestContext.Current.CancellationToken);

        _dialogs.Verify(x => x.Show(_inbox, It.Is<SiblingPageViewModel>(p =>
            p != drafts && p.Title == "Drafts" && p.Note == string.Empty), NavigationAction.Push), Times.Once);
    }

    [Fact]
    public async Task ShowPage_CurrentFolder_LeavesHistoryAlone()
    {
        _inbox.ReplaceCurrent = true;

        await _inbox.ShowPageCommand.Execute("Inbox").ToTask(TestContext.Current.CancellationToken);

        _dialogs.Verify(x => x.Show(_inbox, It.IsAny<INotifyPropertyChanged>(), It.IsAny<NavigationAction?>()), Times.Never);
    }
}
