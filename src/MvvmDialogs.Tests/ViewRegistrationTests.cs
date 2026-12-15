using System.Runtime.CompilerServices;

namespace HanumanInstitute.MvvmDialogs.Tests;

public class ViewRegistrationTests
{
    private readonly FakeDialogManager _manager = new();
    private readonly FakeDialogModel _model = new();
    private readonly FakeView _view = new();

    [Fact]
    public void RegisterView_ModelRequests_ReachOnlyTheCurrentView()
    {
        using var first = _manager.RegisterView(_model, _view);
        _view.RaiseClosed();
        var current = new FakeView();
        using var second = _manager.RegisterView(_model, current);

        _model.Activate();
        _model.Close();

        Assert.Equal(0, _view.CloseCount);
        Assert.Equal(0, _view.ActivateCount);
        Assert.Equal(1, current.CloseCount);
        Assert.Equal(1, current.ActivateCount);
    }

    [Fact]
    public void RegisterView_RepeatedLoads_NotifiesOncePerOpening()
    {
        using var first = _manager.RegisterView(_model, _view);

        _view.RaiseLoaded();
        _view.RaiseLoaded();
        Assert.Equal(1, _model.Loads);
        _view.RaiseClosed();
        using var next = _manager.RegisterView(_model, _view);
        _view.RaiseLoaded();

        Assert.Equal(2, _model.Loads);
    }

    [Fact]
    public void Dispose_WhileOpen_DetachesRequests()
    {
        var registration = _manager.RegisterView(_model, _view);
        registration.Dispose();

        _model.Activate();
        _model.Close();

        Assert.Equal(0, _view.CloseCount);
        Assert.Equal(0, _view.ActivateCount);
    }

    [Fact]
    public void RegisterView_SubscriptionThrows_DetachesEarlierHandler()
    {
        var model = new FailingSubscription();

        var register = () => _manager.RegisterView(model, _view);

        Assert.Throws<InvalidOperationException>(register);
        model.Close();
        Assert.Equal(0, _view.CloseCount);
    }

    [Fact]
    public void Closed_CallbackThrows_DetachesRequests()
    {
        var model = new FailingClose();
        using var registration = _manager.RegisterView(model, _view);

        var close = _view.RaiseClosed;

        Assert.Throws<InvalidOperationException>(close);
        model.Close();
        model.Activate();
        Assert.Equal(0, _view.CloseCount);
        Assert.Equal(0, _view.ActivateCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RegisterView_Released_ModelDoesNotRetainView(bool closed)
    {
        var released = RegisterAndRelease(closed);

        GC.Collect();

        Assert.False(released.IsAlive);
        GC.KeepAlive(_model);
        GC.KeepAlive(_manager);
    }

    // Keep JIT roots for the registered view out of the collection check.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference RegisterAndRelease(bool closed)
    {
        var view = new FakeView();
        var registration = _manager.RegisterView(_model, view);
        if (closed)
        {
            view.RaiseClosed();
        }
        else
        {
            registration.Dispose();
        }
        return new WeakReference(view);
    }

    private class FailingSubscription : FakeDialogModel, IActivable
    {
        event EventHandler? IActivable.RequestActivate
        {
            add => throw new InvalidOperationException();
            remove { }
        }
    }

    private class FailingClose : FakeDialogModel
    {
        public override void OnClosed() => throw new InvalidOperationException();
    }
}
