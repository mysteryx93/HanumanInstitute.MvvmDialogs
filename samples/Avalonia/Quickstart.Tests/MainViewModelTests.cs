using AvaloniaQuickstart.ViewModels;

namespace AvaloniaQuickstart.Tests;

/// <summary>
/// Observes how the main window uses the dialog result.
/// </summary>
public class MainViewModelTests
{
    /// <summary>
    /// Shows how to test the caller without opening a window.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task AddNameCommand_DialogCompletes_AddsOnlyAcceptedNames(bool? result)
    {
        var dialog = new AddNameViewModel
        {
            Name = "Grace"
        };
        var service = new Mock<IDialogService>();
        var model = new MainViewModel(service.Object);
        service.Setup(x => x.CreateViewModel<AddNameViewModel>()).Returns(dialog);
        service.Setup(x => x.ShowDialogAsync(model, dialog)).ReturnsAsync(result);

        await model.AddNameCommand.ExecuteAsync(null);

        Assert.Equal(result == true ? ["Grace"] : [], model.Names);
    }
}
