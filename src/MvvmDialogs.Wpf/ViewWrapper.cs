namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Class wrapping an instance of WPF <see cref="Window"/> within <see cref="IView"/>.
/// </summary>
/// <seealso cref="IView" />
public class ViewWrapper : IView, IViewSync
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ViewWrapper"/> class.
    /// </summary>
    /// <param name="viewModel"></param>
    /// <param name="viewDef"></param>
    public void Initialize(INotifyPropertyChanged viewModel, ViewDefinition viewDef) =>
        InitializeExisting(viewModel, viewDef.Create());

    /// <summary>
    /// Initializes a new instance of the <see cref="ViewWrapper"/> class.
    /// </summary>
    /// <param name="viewModel">The view model to associate with the view.</param>
    /// <param name="view">The view to use.</param>
    public void InitializeExisting(INotifyPropertyChanged viewModel, object view)
    {
        Ref = (Window)view;
        if (!ReferenceEquals(Ref.DataContext, viewModel))
        {
            ViewModel = viewModel;
        }
    }

    /// <summary>
    /// Gets the Window reference held by this class.
    /// </summary>
    public Window Ref { get; internal set; } = default!;

    /// <summary>
    /// Gets the Window reference held by this class.
    /// </summary>
    public object RefObj => Ref;

    /// <summary>
    /// Returns a IWin32Window class that can be used for API calls.
    /// </summary>
    public IWin32Window Win32Window => new Win32Window(Ref);

    /// <summary>
    /// Occurs when the window is loading.
    /// </summary>
    public event EventHandler? Loaded
    {
        add
        {
            if (value == null)
            {
                return;
            }
            if (_loaded == null)
            {
                Ref.Loaded += WindowLoaded;
            }
            _loaded += value;
        }
        remove
        {
            if (_loaded == null)
            {
                return;
            }
            _loaded -= value;
            if (_loaded == null)
            {
                Ref.Loaded -= WindowLoaded;
            }
        }
    }

    private EventHandler? _loaded;

    private void WindowLoaded(object sender, RoutedEventArgs e) => _loaded?.Invoke(sender, e);

    /// <summary>
    /// Occurs when the window is about to close.
    /// </summary>
    public event EventHandler<CancelEventArgs>? Closing
    {
        add
        {
            if (value == null)
            {
                return;
            }
            if (_closing == null)
            {
                Ref.Closing += WindowClosing;
            }
            _closing += value;
        }
        remove
        {
            _closing -= value;
            if (_closing == null)
            {
                Ref.Closing -= WindowClosing;
            }
        }
    }

    private EventHandler<CancelEventArgs>? _closing;

    // Keep a retry approved until every wrapper subscriber has seen the native close attempt.
    private void WindowClosing(object? sender, CancelEventArgs e)
    {
        try
        {
            _closing?.Invoke(sender, e);
        }
        finally
        {
            ClosingConfirmed = false;
        }
    }

    /// <summary>
    /// Occurs when the window is about to close.
    /// </summary>
    public event EventHandler? Closed
    {
        add => Ref.Closed += value;
        remove => Ref.Closed -= value;
    }

    /// <inheritdoc />
    public INotifyPropertyChanged? ViewModel
    {
        get => Ref.DataContext as INotifyPropertyChanged;
        set => Ref.DataContext = value;
    }

    /// <inheritdoc />
    public IView? Owner
    {
        get => Ref.Owner.AsWrapper();
        set =>
            Ref.Owner = value switch
            {
                null => null,
                ViewWrapper w => w.Ref,
                _ => throw new ArgumentException($"Owner must be of type {typeof(ViewWrapper).FullName}")
            };
    }

    /// <inheritdoc />
    public Task ShowDialogAsync(IView? owner) => UiExtensions.RunUiAsync(() => ShowDialog(owner));

    /// <inheritdoc />
    public void ShowDialog(IView? owner)
    {
        Ref.Owner = owner?.RefObj as Window;
        Ref.ShowDialog();
    }

    /// <inheritdoc />
    public void Show(IView? owner)
    {
        Ref.Owner = owner?.RefObj as Window;
        Ref.Show();
    }

    /// <inheritdoc />
    public void Activate() => Ref.Activate();

    /// <inheritdoc />
    public void Close() => Ref.Close();

    /// <inheritdoc />
    public bool IsEnabled
    {
        get => Ref.IsEnabled;
        set => Ref.IsEnabled = value;
    }

    /// <inheritdoc />
    public bool IsVisible => Ref.IsVisible;

    /// <inheritdoc />
    public bool ClosingConfirmed { get; set; }
}
