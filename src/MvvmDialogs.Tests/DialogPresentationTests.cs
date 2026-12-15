using System.Runtime.CompilerServices;

namespace HanumanInstitute.MvvmDialogs.Tests;

public class DialogPresentationTests
{
    private readonly FakeDialogManager _manager = new();
    private readonly FakeDialogModel _owner = new();
    private readonly FakeDialogModel _model = new();
    private readonly FakeView _dialog = new();

    public DialogPresentationTests()
    {
        _manager.MainWindow = new FakeView(_owner);
        _manager.Views.RegisterCustom<FakeDialogModel, FakeView>(() => _dialog);
    }

    [Fact]
    public void Show_KnownOwner_OpensOwnedView()
    {
        _manager.Show(_owner, _model);

        AssertPresented();
    }

    [Fact]
    public async Task ShowAsync_KnownOwner_OpensOwnedView()
    {
        await _manager.ShowAsync(_owner, _model, null, TestContext.Current.CancellationToken);

        AssertPresented();
    }

    [Fact]
    public async Task ShowDialogAsync_KnownOwner_OpensOwnedView()
    {
        await _manager.ShowDialogAsync(_owner, _model);

        AssertPresented();
    }

    [Fact]
    public async Task ShowAsync_CancelledBeforeDispatch_SkipsPresentation()
    {
        var token = new CancellationToken(canceled: true);

        var show = () => _manager.ShowAsync(_owner, _model, null, token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(show);
        Assert.Null(_dialog.ViewModel);
    }

    [Fact]
    public void Show_UnregisteredOwner_RejectsRequest()
    {
        var show = () => _manager.Show(new FakeDialogModel(), _model);

        Assert.Throws<InvalidOperationException>(show);
    }

    [Fact]
    public void Show_PresentationFails_DetachesRequests()
    {
        var error = _dialog.ShowException = new InvalidOperationException();

        var show = () => _manager.Show(null, _model);

        Assert.Same(error, Assert.Throws<InvalidOperationException>(show));
        _model.Close();
        Assert.Equal(0, _dialog.CloseCount);
    }

    [Fact]
    public async Task ShowDialogAsync_PresentationFails_DetachesRequests()
    {
        var error = _dialog.ShowException = new InvalidOperationException();

        var show = () => _manager.ShowDialogAsync(_owner, _model);

        Assert.Same(error, await Assert.ThrowsAsync<InvalidOperationException>(show));
        _model.Close();
        Assert.Equal(0, _dialog.CloseCount);
    }

    [Fact]
    public void Show_PresentationAndRollbackFail_ReportsBothErrors()
    {
        var presentation = new InvalidOperationException();
        var rollback = new InvalidOperationException();
        var view = new Mock<IView>();
        view.Setup(x => x.Show(null)).Throws(presentation);
        view.SetupRemove(x => x.Closed -= It.IsAny<EventHandler>()).Throws(rollback);
        var manager = new FakeDialogManager();
        manager.Views.RegisterCustom<FakeDialogModel, IView>(() => view.Object);

        var show = () => manager.Show(null, _model);

        var errors = Assert.Throws<AggregateException>(show).Flatten().InnerExceptions;
        Assert.Contains(presentation, errors);
        Assert.Contains(rollback, errors);
    }

    [Fact]
    public void Show_PresentationFails_ModelDoesNotRetainView()
    {
        var manager = new FakeDialogManager();
        WeakReference? reference = null;
        manager.Views.RegisterCustom<FakeDialogModel, FakeView>(() =>
        {
            var dialog = new FakeView { ShowException = new InvalidOperationException() };
            reference = new WeakReference(dialog);
            return dialog;
        });
        FailPresentation(manager);

        GC.Collect();

        Assert.NotNull(reference);
        Assert.False(reference.IsAlive);
        GC.KeepAlive(_model);
        GC.KeepAlive(manager);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void FailPresentation(FakeDialogManager manager) =>
        Assert.Throws<InvalidOperationException>(() => manager.Show(null, _model));

    private void AssertPresented()
    {
        Assert.Same(_model, _dialog.ViewModel);
        Assert.Same(_manager.MainWindow, _manager.RegisteredOwner);
        Assert.Same(_manager.MainWindow, _dialog.PresentedTo);
    }
}
