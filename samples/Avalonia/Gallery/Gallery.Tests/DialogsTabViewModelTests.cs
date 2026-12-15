using ReactiveUI.Builder;
using System;

namespace AvaloniaGallery.Tests;

/// <summary>
/// Checks which window the gallery asks to close.
/// </summary>
public class DialogsTabViewModelTests
{
    [Fact]
    public async Task ShowChildAndWaitCommand_PresentationPending_ReportsCompletionAfterAwait()
    {
        RxAppBuilder.CreateReactiveUIBuilder().WithCoreServices().BuildApp();
        var service = new Mock<IDialogService>();
        var child = new ChildViewModel(service.Object);
        service.Setup(x => x.CreateViewModel<ChildViewModel>()).Returns(child);
        var model = new DialogsTabViewModel(service.Object);
        var owner = new MainViewModel(service.Object, model, new(service.Object), new(service.Object));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var presented = new TaskCompletionSource();
        service.Setup(x => x.ShowAsync(owner, child)).Returns(Present);

        var command = model.ShowChildAndWaitCommand.Execute().ToTask(TestContext.Current.CancellationToken);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        var statusWhilePresenting = child.Status;
        presented.SetResult();
        await command;

        Assert.Equal("Presenting…", statusWhilePresenting);
        Assert.Equal("Presentation complete.", child.Status);
        Assert.Equal("Child 1 presented.", model.Message);

        Task Present()
        {
            started.SetResult();
            return presented.Task;
        }
    }

    [Theory]
    [InlineData(-1, NavigationAction.Push)]
    [InlineData(1, NavigationAction.Replace)]
    [InlineData(2, NavigationAction.Reset)]
    [InlineData(3, NavigationAction.NewWindow)]
    public async Task ShowChildCommand_HistorySelection_PassesAction(int position, NavigationAction expected)
    {
        RxAppBuilder.CreateReactiveUIBuilder().WithCoreServices().BuildApp();
        var manager = new Mock<HanumanInstitute.MvvmDialogs.Avalonia.DialogManager>(null, null, null, null, null);
        manager.SetupGet(x => x.UsesNavigation).Returns(true);
        manager.SetupGet(x => x.OpensWindows).Returns(true);
        var service = new Mock<IDialogService>();
        service.SetupGet(x => x.DialogManager).Returns(manager.Object);
        var owner = new ChildViewModel(service.Object);
        var child = new ChildViewModel(service.Object);
        service.Setup(x => x.CreateViewModel<ChildViewModel>()).Returns(child);
        owner.HistoryOptions.CurrentPosition = position;

        await owner.ShowChildCommand.Execute().ToTask(TestContext.Current.CancellationToken);

        service.Verify(x => x.Show(owner, child, expected), Times.Once);
    }

    [Fact]
    public async Task CloseAll_WithOpenChildren_RequestsOnlyOwnerClose()
    {
        RxAppBuilder.CreateReactiveUIBuilder().WithCoreServices().BuildApp();
        var service = new Mock<IDialogService>();
        service.Setup(x => x.CreateViewModel<ChildViewModel>()).Returns(() => new(service.Object));
        var model = new DialogsTabViewModel(service.Object);
        var owner = new MainViewModel(service.Object, model, new(service.Object), new(service.Object));
        await model.ShowChildCommand.Execute().ToTask(TestContext.Current.CancellationToken);
        await model.ShowChildCommand.Execute().ToTask(TestContext.Current.CancellationToken);

        await model.CloseAllCommand.Execute().ToTask(TestContext.Current.CancellationToken);

        service.Verify(x => x.Close(owner), Times.Once);
        service.Verify(x => x.Close(It.Is<INotifyPropertyChanged>(y => y != owner)), Times.Never);
    }
}
