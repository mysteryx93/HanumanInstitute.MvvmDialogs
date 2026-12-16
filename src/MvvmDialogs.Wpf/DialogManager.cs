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
            IViewLocator? viewLocator = null, IDialogFactory? dialogFactory = null,
            ILogger<DialogManager>? logger = null, Dispatcher? dispatcher = null)
            :
            base(
                viewLocator ?? new ViewLocatorBase(),
                dialogFactory ?? new DialogFactory(),
                logger)
        {
            // The designer may have no Application; its views run on the current thread.
            _dispatcher = dispatcher ?? Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        }

        /// <inheritdoc />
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

            void Closing(object? sender, CancelEventArgs e) => CloseBranch(dialog, e);
        }

        // Keep one wrapper identity for the lifetime of a managed window.
        private IView? FindManagedWindow(Window window) => _windows.TryGetValue(window, out var view) ? view : null;

        private IView? FindOrWrapWindow(Window? window) =>
            window == null ? null : FindManagedWindow(window) ?? window.AsWrapper();

        /// <inheritdoc />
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
            ThrowIfModalModelIsOpen(viewModel);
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
                RollbackViewRegistration(registration, error);
                throw;
            }

            Logger?.ModalClosed(viewDef.ViewType, viewModel.DialogResult);
        }

        /// <inheritdoc />
        public object? ShowFrameworkDialog<TSettings>(INotifyPropertyChanged? ownerViewModel, TSettings settings)
            where TSettings : DialogSettingsBase
        {
            Logger?.FrameworkDialogOpening(settings.GetType(), settings.Title);

            var owner = FindViewByViewModelOrThrow(ownerViewModel);
            if (owner == null && UseFallbackOwner(settings) && GetMainWindow() is { IsVisible: true } main)
            {
                owner = main;
            }
            var result = DialogFactory.AsSync().ShowDialog(owner, settings);

            Logger?.FrameworkDialogClosed(settings.GetType(), FormatDialogResult(result));
            return result;
        }

        /// <inheritdoc />
        protected override bool UseFallbackOwner(DialogSettingsBase settings)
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

        /// <inheritdoc />
        protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef) => new ViewWrapper();

        private static IEnumerable<Window> Windows =>
            Application.Current.Windows.Cast<Window>();

        /// <inheritdoc />
        public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel)
        {
            var window = Windows.FirstOrDefault(x => ReferenceEquals(viewModel, x.DataContext));
            return FindOrWrapWindow(window) ?? FindRegisteredView(viewModel);
        }

        /// <inheritdoc />
        public override IView? GetMainWindow() =>
            FindOrWrapWindow(Application.Current?.MainWindow);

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

        /// <inheritdoc />
        protected override void DispatchSync(Action action)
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

        /// <inheritdoc />
        public override Task<TResult> DispatchAsync<TResult>(Func<TResult> action) =>
            _dispatcher.CheckAccess()
                ? base.DispatchAsync(action)
                : _dispatcher.InvokeAsync(action, DispatcherPriority.Render).Task;

        /// <inheritdoc />
        protected override void Dispatch(Action action)
        {
            if (_dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                _dispatcher.BeginInvoke(action, DispatcherPriority.Render);
            }
        }
    }
}
