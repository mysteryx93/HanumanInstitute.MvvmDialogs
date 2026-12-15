using Microsoft.Extensions.Logging;

namespace HanumanInstitute.MvvmDialogs.Tests;

/// <summary>
/// Verifies shared log helpers and activation results.
/// </summary>
public class LoggingTests
{
    [Fact]
    public void LogHandlerFailure_Exception_LogsErrorAndLetsItContinue()
    {
        var logger = new FakeLogger<object>();
        var error = new InvalidOperationException("Handler failed.");

        var caught = logger.LogHandlerFailure(error, "Back request");

        Assert.False(caught);
        var entry = Assert.Single(logger.WithEvent(11));
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(error, entry.Exception);
        Assert.Equal("Back request", entry.Values["Handler"]);
    }

    [Fact]
    public void LogHandlerFailure_Cancellation_LogsNothing()
    {
        var logger = new FakeLogger<object>();

        var caught = logger.LogHandlerFailure(new OperationCanceledException(), "Back request");

        Assert.False(caught);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public void Activate_ViewRefuses_ReturnsFalseAndLogs()
    {
        var logger = new FakeLogger<IDialogManager>();
        var model = new FakeDialogModel();
        var view = new FakeView { ActivateResult = false };
        var manager = new Mock<IDialogManager>();
        manager.Setup(x => x.FindViewByViewModel(model)).Returns(view);
        manager.Setup(x => x.Logger).Returns(logger);
        var service = new FakeDialogService(manager.Object);

        var activated = service.Activate(model);

        Assert.False(activated);
        Assert.Equal(typeof(FakeDialogModel), Assert.Single(logger.WithEvent(10)).Values["ViewModelType"]);
    }
}
