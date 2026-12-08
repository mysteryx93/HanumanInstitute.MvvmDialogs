using ReactiveUI.Builder;
using System;

namespace AvaloniaGallery.Tests;

/// <summary>
/// Checks which window the gallery asks to close.
/// </summary>
public class DialogsTabViewModelTests
{
    [Fact]
    public async Task ShowChildCommand_PresentationPending_ReportsCompletionAfterAwait()
    {
        RxAppBuilder.CreateReactiveUIBuilder().WithCoreServices().BuildApp();
        var service = new Mock<IDialogService>();
        var child = new ChildViewModel(service.Object);
        service.Setup(x => x.CreateViewModel<ChildViewModel>()).Returns(child);
        var model = new DialogsTabViewModel(service.Object);
        var owner = new MainViewModel(service.Object, model, new(service.Object), new(service.Object));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var presented = new TaskCompletionSource();
        service.Setup(x => x.ShowAsync(owner, child, null)).Returns(Present);

        var command = model.ShowChildCommand.Execute().ToTask(TestContext.Current.CancellationToken);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        var statusWhilePresenting = child.PresentationStatus;
        presented.SetResult();
        await command;

        Assert.Equal("Presenting…", statusWhilePresenting);
        Assert.Equal("Presentation complete.", child.PresentationStatus);
        Assert.Equal("Child 1 presented.", model.Message);

        Task Present()
        {
            started.SetResult();
            return presented.Task;
        }
    }

    [Fact]
    public async Task CloseAllAndQuit_WithOpenChildren_RequestsOnlyOwnerClose()
    {
        RxAppBuilder.CreateReactiveUIBuilder().WithCoreServices().BuildApp();
        var service = new Mock<IDialogService>();
        service.Setup(x => x.CreateViewModel<ChildViewModel>()).Returns(() => new(service.Object));
        var model = new DialogsTabViewModel(service.Object);
        var owner = new MainViewModel(service.Object, model, new(service.Object), new(service.Object));
        await model.OpenChildCommand.Execute().ToTask(TestContext.Current.CancellationToken);
        await model.OpenChildCommand.Execute().ToTask(TestContext.Current.CancellationToken);

        await model.CloseAllAndQuitCommand.Execute().ToTask(TestContext.Current.CancellationToken);

        service.Verify(x => x.Close(owner), Times.Once);
        service.Verify(x => x.Close(It.Is<INotifyPropertyChanged>(y => y != owner)), Times.Never);
    }
}
