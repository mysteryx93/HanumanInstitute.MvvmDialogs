namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class FakeNavigationSurface : INavigationSurface<object>
{
    public FakeNavigationSurface() => Stack = new(this);

    public FakeDialogManager DialogManager { get; } = new();
    public NavigationStack<FakePage, object> Stack { get; }
    public object? CurrentView { get; set; }

    public class FakeModel : INotifyPropertyChanged, IViewLoaded, IViewClosed
    {
        public event PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
        public int LoadedCount { get; private set; }
        public int ClosedCount { get; private set; }

        public void OnLoaded() => LoadedCount++;
        public void OnClosed() => ClosedCount++;
    }

    public class FakeEditor : FakeModel, IViewClosing
    {
        public bool Approve { get; init; }
        public int ClosingRaised { get; private set; }
        public int ClosingAsyncRaised { get; private set; }

        public void OnClosing(CancelEventArgs e)
        {
            ClosingRaised++;
            e.Cancel = true;
        }

        public Task OnClosingAsync(CancelEventArgs e)
        {
            ClosingAsyncRaised++;
            e.Cancel = !Approve;
            return Task.CompletedTask;
        }
    }

    public class FakePage : NavigationEntry<object>
    {
        private readonly FakeNavigationSurface _host;

        public FakePage(FakeNavigationSurface host, INotifyPropertyChanged? model = null)
        {
            _host = host;
            Initialize(model ?? new FakeModel(), new(typeof(object), () => new object()));
        }

        public Action? Binding { get; set; }
        public Task<bool>? CloseDecision { get; set; }
        public Func<Task<bool>>? Confirm { get; set; }
        // Stands in for the cache mode a view declares.
        public NavigationViewCacheMode? DeclaredViewCacheMode { get; set; }
        // Stands in for the transition a view declares.
        public object? DeclaredTransition { get; set; }
        public override object RefObj => Ref!;
        public override bool IsEnabled { get; set; } = true;
        public override bool IsVisible => Ref is { } view && ReferenceEquals(view, _host.CurrentView);

        protected override void Bind(object view, INotifyPropertyChanged model) => Binding?.Invoke();
        protected override NavigationViewCacheMode GetViewCacheMode(object view) => DeclaredViewCacheMode ?? NavigationViewCacheMode.WeakCache;
        protected override object? GetTransition(object view) => DeclaredTransition;
        protected override Task<bool> ConfirmCloseAsync() => Confirm?.Invoke() ?? CloseDecision ?? _host.DialogManager.ConfirmViewClosingAsync(this);
        protected override Task CloseAsync() => _host.Stack.RequestCloseAsync(this);

        public override void Show(IView? owner) => throw new NotSupportedException();
        public override Task ShowDialogAsync(IView owner) => throw new NotSupportedException();
        public override bool Activate() => throw new NotSupportedException();
    }
}