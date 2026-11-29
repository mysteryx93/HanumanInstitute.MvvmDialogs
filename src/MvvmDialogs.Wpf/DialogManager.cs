using System.Runtime.CompilerServices;

namespace HanumanInstitute.MvvmDialogs.Wpf
{
    /// <summary>
    /// DialogManager that supports extra sync methods to show dialogs.
    /// </summary>
    public class DialogManager : DialogManagerBase<Window>, IDialogManagerSync
    {
        private readonly ConditionalWeakTable<Window, IView> _windows = new();
        private readonly Dispatcher _dispatcher;

        /// <inheritdoc />
        public DialogManager(
            IViewLocator? viewLocator = null,
            IDialogFactory? dialogFactory = null,
            ILogger<DialogManager>? logger = null,
            Dispatcher? dispatcher = null)
            :
            base(
                viewLocator ?? new ViewLocatorBase(),
                dialogFactory ?? new DialogFactory(),
                logger)
        {
            _dispatcher = dispatcher ?? Application.Current.Dispatcher;
        }

                protected override bool IsDesignMode => DesignerProperties.GetIsInDesignMode(new());

        /// <inheritdoc />
        public override IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null)
        {
            if (dialog is not ViewWrapper wrapper)
            {
                return base.RegisterView(viewModel, dialog, owner);
            }

            var window = wrapper.Ref;
            _windows.Add(window, dialog);
            return SubscribeToViewEvents(viewModel, dialog, true, Closing, () => _windows.Remove(window));

            async void Closing(object? sender, CancelEventArgs e) => await CloseBranchAsync(dialog, e);
        }

        // Keep one wrapper identity for the lifetime of a managed window.
        private IView? FindManagedWindow(Window window) => _windows.TryGetValue(window, out var view) ? view : null;

        private IView? FindOrWrapWindow(Window? window) =>
            window == null ? null : FindManagedWindow(window) ?? window.AsWrapper();

                protected override IEnumerable<IView>? GetOwnedViews(IView owner)
        {
            var window = (Window)owner.RefObj;
            if (FindManagedWindow(window) != owner)
            {
                return null;
            }
            return window.OwnedWindows.Cast<Window>().Select(FindManagedWindow).OfType<IView>();
        }

        /// <inheritdoc />
        public virtual void ShowDialog(INotifyPropertyChanged ownerViewModel, IModalDialogViewModel viewModel)
        {
            var viewDef = LocateView(viewModel, ownerViewModel);

            var owner = FindViewByViewModelOrThrow(ownerViewModel);
            var dialog = CreateDialog(viewModel, viewDef);
            var registration = RegisterView(viewModel, dialog, owner);
            try
            {
                dialog.AsSync().ShowDialog(owner);
            }
            catch (Exception error)
            {
                ViewRegistration.Rollback(registration, error);
                throw;
            }

            Logger?.LogInformation("View: {View}; Result: {Result}", viewDef.ViewType, viewModel.DialogResult);
        }

        /// <inheritdoc />
        public object? ShowFrameworkDialog<TSettings>(INotifyPropertyChanged? ownerViewModel, TSettings settings, Func<object?, string>? resultToString = null)
            where TSettings : DialogSettingsBase
        {
            Logger?.LogInformation("Dialog: {Dialog}; Title: {Title}", settings.GetType().Name, settings.Title);

            var owner = FindViewByViewModelOrThrow(ownerViewModel);
            var result = DialogFactory.AsSync().ShowDialog(owner, settings);

            Logger?.LogInformation("Dialog: {Dialog}; Result: {Result}", settings?.GetType().Name, resultToString != null ? resultToString(result) : result?.ToString());
            return result;
        }

                internal override bool UseFallbackOwner(DialogSettingsBase settings)
        {
            if (settings is MessageBoxSettings)
            {
                for (IDialogFactory? factory = DialogFactory; factory != null; factory = factory.Chain)
                {
                    if (factory is DialogFactory wpfFactory)
                    {
                        return !wpfFactory.UsesDesktopNotifications;
                    }
                }
            }
            return true;
        }

                protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef) => new ViewWrapper();

        private static IEnumerable<Window> Windows =>
            Application.Current.Windows.Cast<Window>();

        /// <inheritdoc />
        public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel)
        {
            var window = Windows.FirstOrDefault(x => ReferenceEquals(viewModel, x.DataContext));
            return FindOrWrapWindow(window);
        }

        /// <inheritdoc />
        public override IView? GetMainWindow() =>
            FindOrWrapWindow(Application.Current.MainWindow);

        /// <inheritdoc />
        public override IView? GetDummyWindow()
        {
            var parent = new Window
            {
                Height = 1,
                Width = 1,
                WindowStyle = WindowStyle.None,
                ShowInTaskbar = false,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = Brushes.Transparent
            };
            parent.Show();
            return parent.AsWrapper();
        }

                protected override void Dispatch(Action action)
        {
            if (_dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                _dispatcher.Invoke(action, DispatcherPriority.Render);
            }
        }

                protected override Task<T> DispatchAsync<T>(Func<T> action) =>
            _dispatcher.CheckAccess() ? Task.FromResult(action()) : _dispatcher.InvokeAsync(action, DispatcherPriority.Render).Task;
    }
}
