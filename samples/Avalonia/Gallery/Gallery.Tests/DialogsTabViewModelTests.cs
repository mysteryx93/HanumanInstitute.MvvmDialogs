using ReactiveUI.Builder;

namespace AvaloniaGallery.Tests;

/// <summary>
/// Checks which window the gallery asks to close.
/// </summary>
public class DialogsTabViewModelTests
{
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
        service.Verify(x => x.Close(It.Is<INotifyPropertyChanged>(vm => vm != owner)), Times.Never);
    }
}
