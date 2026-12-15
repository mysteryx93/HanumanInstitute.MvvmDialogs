using System;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using MvvmDialogs.Samples;

namespace AvaloniaGallery.Tests;

public class MessageBoxDemoTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShowTwoAsync_RequestsPending_UsesManagerSettingAndReportsCompletionOrder(bool allowConcurrentDialogs)
    {
        var manager = new Mock<IDialogManager>();
        manager.SetupProperty(x => x.AllowConcurrentDialogs, allowConcurrentDialogs);
        var service = Mock.Of<IDialogService>(x => x.DialogManager == manager.Object);
        var first = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var options = new List<bool>();
        manager.Setup(x => x.ShowFrameworkDialogAsync(null, It.IsAny<MessageBoxSettings>()))
            .Returns(() =>
            {
                options.Add(manager.Object.AllowConcurrentDialogs);
                return options.Count == 1 ? first.Task : Task.FromResult<object?>(false);
            });
        var results = new List<string>();

        var pending = MessageBoxDemo.ShowTwoAsync(service, null, CreateMessageBox, results.Add);
        var submitted = options.ToArray();
        first.SetResult(true);
        await pending;

        Assert.Equal([allowConcurrentDialogs, allowConcurrentDialogs], submitted);
        manager.VerifySet(x => x.AllowConcurrentDialogs = It.IsAny<bool>(), Times.Never);
        Assert.Equal("Second: No → First: Yes", results[^1]);
    }

    [Fact]
    public async Task ShowTwoAsync_ProviderRejectsSecondRequest_ReportsBothOutcomes()
    {
        var manager = new Mock<IDialogManager>();
        var service = Mock.Of<IDialogService>(x => x.DialogManager == manager.Object);
        manager.SetupSequence(x => x.ShowFrameworkDialogAsync(null, It.IsAny<MessageBoxSettings>()))
            .ReturnsAsync(true)
            .ThrowsAsync(new InvalidOperationException("Dialog already open"));
        var results = new List<string>();

        await MessageBoxDemo.ShowTwoAsync(service, null, CreateMessageBox, results.Add);

        Assert.Contains("First: Yes", results[^1]);
        Assert.Contains("Second: Dialog already open", results[^1]);
    }

    private static MessageBoxSettings CreateMessageBox(string title, string content) =>
        new() { Title = title, Content = content, Button = MessageBoxButton.YesNo };
}
