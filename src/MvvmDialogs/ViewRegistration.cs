namespace HanumanInstitute.MvvmDialogs;

// Owns a view's event subscriptions and any host tracking released with them.
internal class ViewRegistration : IDisposable
{
    private Action? _detach;

    // Registration handles are created while attaching handlers.
    private ViewRegistration() { }

    // Attaches model requests and the selected view lifecycle handlers.
    // Releases any subscriptions already attached if registration fails.
    internal static ViewRegistration Attach(
        INotifyPropertyChanged? viewModel,
        IView dialog,
        Action<Action> dispatch,
        bool forwardLoadedAndClosed,
        EventHandler<CancelEventArgs>? closingHandler,
        Action? unregister)
    {
        var registration = new ViewRegistration
        {
            _detach = unregister
        };
        try
        {
            if (viewModel is ICloseable closable)
            {
                void CloseHandler(object? sender, EventArgs e) => dispatch(dialog.Close);
                registration.Add(() => closable.RequestClose -= CloseHandler);
                closable.RequestClose += CloseHandler;
            }
            if (viewModel is IActivable activable)
            {
                void ActivateHandler(object? sender, EventArgs e) => dispatch(dialog.Activate);
                registration.Add(() => activable.RequestActivate -= ActivateHandler);
                activable.RequestActivate += ActivateHandler;
            }
            if (closingHandler != null)
            {
                registration.Add(() => dialog.Closing -= closingHandler);
                dialog.Closing += closingHandler;
            }
            if (forwardLoadedAndClosed && viewModel is IViewLoaded loaded)
            {
                var loadNotified = 0;

                void LoadedHandler(object? sender, EventArgs e)
                {
                    if (Interlocked.Exchange(ref loadNotified, 1) == 0)
                    {
                        loaded.OnLoaded();
                    }
                }

                registration.Add(() => dialog.Loaded -= LoadedHandler);
                dialog.Loaded += LoadedHandler;
            }
            var closed = forwardLoadedAndClosed ? viewModel as IViewClosed : null;
            if (registration._detach != null || closed != null)
            {
                void ClosedHandler(object? sender, EventArgs e)
                {
                    registration.Dispose();
                    closed?.OnClosed();
                }

                registration.Add(() => dialog.Closed -= ClosedHandler);
                dialog.Closed += ClosedHandler;
            }
            return registration;
        }
        catch (Exception error)
        {
            Rollback(registration, error);
            throw;
        }
    }

    // Releases a registration after a failed attach or show operation.
    // Releasing the registration also fails.
    internal static void Rollback(IDisposable registration, Exception error)
    {
        try
        {
            registration.Dispose();
        }
        catch (Exception rollbackError)
        {
            throw new AggregateException(error, rollbackError);
        }
    }

    // Records a detach before invoking an event accessor that may throw.
    private void Add(Action detach) => _detach += detach;

    // Removes all tracked subscriptions and releases host tracking once.
    // One or more cleanup actions fail.
    public void Dispose()
    {
        var detach = Interlocked.Exchange(ref _detach, null);
        if (detach == null)
        {
            return;
        }

        List<Exception>? errors = null;
        foreach (Action action in detach.GetInvocationList())
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                errors ??= [];
                errors.Add(error);
            }
        }

        if (errors != null)
        {
            throw new AggregateException(errors);
        }
    }
}
