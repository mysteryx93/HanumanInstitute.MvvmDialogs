using FluentAvalonia.UI.Controls;
using HanumanInstitute.MvvmDialogs.Avalonia.Fluent;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Checks the result returned by the FluentAvalonia dialog service extensions.
/// </summary>
public class FluentDialogServiceTests
{
    /// <summary>
    /// Preserves standard task dialog results and maps other results to None.
    /// </summary>
    [Theory]
    [InlineData(FATaskDialogStandardResult.OK, FATaskDialogStandardResult.OK)]
    [InlineData(null, FATaskDialogStandardResult.None)]
    [InlineData("custom result", FATaskDialogStandardResult.None)]
    public async Task ShowTaskDialogAsync_NativeResult_ReturnsStandardResult(object nativeResult, FATaskDialogStandardResult expected)
    {
        var owner = Mock.Of<INotifyPropertyChanged>();
        var settings = new TaskDialogSettings();
        var manager = new Mock<IDialogManager>();
        manager.Setup(x => x.ShowFrameworkDialogAsync(owner, settings, null)).ReturnsAsync(nativeResult);
        var service = Mock.Of<IDialogService>(x => x.DialogManager == manager.Object);

        var result = await service.ShowTaskDialogAsync(owner, settings);

        Assert.Equal(expected, result);
    }
}
