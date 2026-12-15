namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

[Trait("Category", "Integration")]
public class WindowRegistrationTests
{
    [Fact(Explicit = true)]
    public async Task RegisterView_WhenWindowSubscriptionThrows_AllowsRetry()
    {
        await using var ui = new HeadlessSession();
        await ui.Run(() =>
        {
            var manager = new DialogManager();
            var viewModel = new RegistrationProbe();
            var dialog = new ViewWrapper();
            dialog.InitializeExisting(viewModel, new Window());

            Assert.Throws<InvalidOperationException>(() => manager.RegisterView(viewModel, dialog));
            viewModel.FailSubscription = false;
            using var registration = manager.RegisterView(viewModel, dialog);
        });
    }

    [Fact(Explicit = true)]
    public async Task Close_NativeWindowSubscriberThrows_StillNotifiesViewModel()
    {
        await using var ui = new HeadlessSession();
        await ui.Run(() =>
        {
            var manager = new DialogManager();
            var model = new FirstViewModel();
            var view = new ViewWrapper();
            view.InitializeExisting(model, new Window());
            var failure = new InvalidOperationException("Close subscriber failed.");
            Exception reported = null;
            view.Closed += (_, _) => throw failure;
            using var events = manager.RegisterView(model, view);
            Dispatcher.UIThread.UnhandledException += OnUnhandled;
            try
            {
                view.Show(null);
                view.Close();
                Dispatcher.UIThread.RunJobs();
                Assert.Same(failure, reported);
                Assert.Equal(1, model.ClosedCount);
            }
            finally
            {
                Dispatcher.UIThread.UnhandledException -= OnUnhandled;
            }

            void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
            {
                reported = e.Exception;
                e.Handled = true;
            }
        });
    }

    // Throws after the manager has subscribed to RequestClose.
    private class RegistrationProbe : FirstViewModel, IActivable
    {
        public bool FailSubscription { get; set; } = true;

        event EventHandler IActivable.RequestActivate
        {
            add
            {
                if (FailSubscription)
                {
                    throw new InvalidOperationException("Subscription failed.");
                }
            }
            remove { }
        }
    }
}
