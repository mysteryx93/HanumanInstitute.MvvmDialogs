namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Defines every MvvmDialogs log message with its event ID and level.
/// Platform packages and custom platforms log through these methods so that messages stay consistent.
/// Routine operations log at Debug. Failures log at Warning or Error.
/// </summary>
public static partial class MvvmDialogsLog
{
    /// <summary>
    /// Logs that the view locator resolved the view of a view model.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewType">The located view type.</param>
    /// <param name="viewModelType">The view model type.</param>
    /// <param name="ownerType">The owner view model type, or null.</param>
    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, Message = "Located {ViewType} for {ViewModelType}, owned by {OwnerType}")]
    public static partial void ViewLocated(this ILogger logger, Type viewType, Type viewModelType, Type? ownerType);

    /// <summary>
    /// Logs that a modal view closed.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewType">The modal view type.</param>
    /// <param name="dialogResult">The dialog result of its view model.</param>
    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "{ViewType} closed with result {DialogResult}")]
    public static partial void ModalClosed(this ILogger logger, Type viewType, bool? dialogResult);

    /// <summary>
    /// Logs that a framework dialog, such as a message box or a file picker, is opening.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="settingsType">The settings type that selects the dialog.</param>
    /// <param name="title">The dialog title.</param>
    [LoggerMessage(EventId = 3, Level = LogLevel.Debug, Message = "Opening {SettingsType} titled {Title}")]
    public static partial void FrameworkDialogOpening(this ILogger logger, Type settingsType, string title);

    /// <summary>
    /// Logs the result of a framework dialog.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="settingsType">The settings type that selected the dialog.</param>
    /// <param name="result">The result described for the log.</param>
    [LoggerMessage(EventId = 4, Level = LogLevel.Debug, Message = "{SettingsType} returned {Result}")]
    public static partial void FrameworkDialogClosed(this ILogger logger, Type settingsType, string? result);

    /// <summary>
    /// Logs that a view is being activated.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewType">The view type, or null when unknown.</param>
    /// <param name="viewModelType">The view model type.</param>
    [LoggerMessage(EventId = 5, Level = LogLevel.Debug, Message = "Activating {ViewType} for {ViewModelType}")]
    public static partial void ViewActivating(this ILogger logger, Type? viewType, Type viewModelType);

    /// <summary>
    /// Logs that a view is being closed.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewType">The view type, or null when unknown.</param>
    /// <param name="viewModelType">The view model type.</param>
    [LoggerMessage(EventId = 6, Level = LogLevel.Debug, Message = "Closing {ViewType} for {ViewModelType}")]
    public static partial void ViewClosing(this ILogger logger, Type? viewType, Type viewModelType);

    /// <summary>
    /// Logs that no open view matches a view model.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewModelType">The view model type.</param>
    [LoggerMessage(EventId = 7, Level = LogLevel.Debug, Message = "No open view for {ViewModelType}")]
    public static partial void ViewNotFound(this ILogger logger, Type viewModelType);

    /// <summary>
    /// Logs that closing a view threw.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="error">The exception thrown while closing.</param>
    /// <param name="viewType">The view type, or null when unknown.</param>
    /// <param name="viewModelType">The view model type.</param>
    [LoggerMessage(EventId = 8, Level = LogLevel.Warning, Message = "Closing {ViewType} for {ViewModelType} failed")]
    public static partial void CloseFailed(this ILogger logger, Exception error, Type? viewType, Type viewModelType);

    /// <summary>
    /// Logs that a view failed to show after Show returned to its caller.
    /// The exception is then rethrown on the UI thread.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="error">The exception thrown while showing.</param>
    /// <param name="viewModelType">The view model type.</param>
    [LoggerMessage(EventId = 9, Level = LogLevel.Error, Message = "Showing {ViewModelType} failed after Show returned")]
    public static partial void ShowFailed(this ILogger logger, Exception error, Type viewModelType);

    /// <summary>
    /// Logs that an open view could not come forward, such as a page that owns a modal or a request during a page animation.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewType">The view type, or null when unknown.</param>
    /// <param name="viewModelType">The view model type.</param>
    [LoggerMessage(EventId = 10, Level = LogLevel.Debug, Message = "Could not activate {ViewType} for {ViewModelType}")]
    public static partial void ViewNotActivated(this ILogger logger, Type? viewType, Type viewModelType);

    /// <summary>
    /// Logs that an event handler failed, such as a Back request or a window closing.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="error">The exception thrown by the handler.</param>
    /// <param name="handler">What the handler responds to.</param>
    [LoggerMessage(EventId = 11, Level = LogLevel.Error, Message = "{Handler} failed")]
    public static partial void HandlerFailed(this ILogger logger, Exception error, string handler);

    /// <summary>
    /// Logs the failure of an event handler that has no caller to receive it, and lets the exception continue.
    /// Use it as an exception filter: it returns false, so the exception still surfaces on the UI thread.
    /// Cancellation is not logged.
    /// </summary>
    /// <param name="logger">The logger to write to, or null.</param>
    /// <param name="error">The exception thrown by the handler.</param>
    /// <param name="handler">What the handler responds to.</param>
    /// <returns>Always false.</returns>
    public static bool LogHandlerFailure(this ILogger? logger, Exception error, string handler)
    {
        if (error is not OperationCanceledException)
        {
            logger?.HandlerFailed(error, handler);
        }
        return false;
    }

    /// <summary>
    /// Logs that a page became current.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewModelType">The view model type of the page.</param>
    /// <param name="history">How the page changed Back history.</param>
    /// <param name="count">The number of pages in history.</param>
    [LoggerMessage(EventId = 20, Level = LogLevel.Debug, Message = "Showed {ViewModelType} with {History}; history has {Count} pages")]
    public static partial void PageShown(this ILogger logger, Type viewModelType, NavigationAction history, int count);

    /// <summary>
    /// Logs that a page closed itself while loading, leaving history unchanged.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewModelType">The view model type of the page.</param>
    [LoggerMessage(EventId = 21, Level = LogLevel.Debug, Message = "{ViewModelType} closed while loading; history is unchanged")]
    public static partial void PageClosedWhileLoading(this ILogger logger, Type viewModelType);

    /// <summary>
    /// Logs that a page request waits for the running page change.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewModelType">The view model type of the page.</param>
    [LoggerMessage(EventId = 22, Level = LogLevel.Debug, Message = "{ViewModelType} waits for the running page change")]
    public static partial void PageWaiting(this ILogger logger, Type viewModelType);

    /// <summary>
    /// Logs that a page request was canceled, such as when its owner or host closed.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewModelType">The view model type of the page.</param>
    [LoggerMessage(EventId = 23, Level = LogLevel.Debug, Message = "Showing {ViewModelType} was canceled")]
    public static partial void PageShowCanceled(this ILogger logger, Type viewModelType);

    /// <summary>
    /// Logs that a page opened as a modal of another page.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewModelType">The view model type of the modal page.</param>
    /// <param name="ownerType">The view model type of its owner, or null.</param>
    [LoggerMessage(EventId = 24, Level = LogLevel.Debug, Message = "Opened {ViewModelType} as a modal of {OwnerType}")]
    public static partial void ModalPageOpened(this ILogger logger, Type viewModelType, Type? ownerType);

    /// <summary>
    /// Logs that pages left history.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="closedTypes">The view model types of the closed pages.</param>
    /// <param name="currentType">The view model type of the current page, or null when history is empty.</param>
    [LoggerMessage(EventId = 25, Level = LogLevel.Debug, Message = "Closed {ClosedTypes}; {CurrentType} is current")]
    public static partial void PagesClosed(this ILogger logger, string closedTypes, Type? currentType);

    /// <summary>
    /// Logs that a page declined to close through IViewClosing.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewModelType">The view model type of the page.</param>
    [LoggerMessage(EventId = 26, Level = LogLevel.Debug, Message = "{ViewModelType} declined to close")]
    public static partial void CloseDeclined(this ILogger logger, Type viewModelType);

    /// <summary>
    /// Logs that Back was ignored because a page change is running.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    [LoggerMessage(EventId = 27, Level = LogLevel.Debug, Message = "Back ignored during a page change")]
    public static partial void BackIgnored(this ILogger logger);

    /// <summary>
    /// Logs that the pending result of a modal page was canceled because the page left history.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="viewModelType">The view model type of the modal page.</param>
    [LoggerMessage(EventId = 28, Level = LogLevel.Debug, Message = "The pending result of {ViewModelType} was canceled")]
    public static partial void ModalResultCanceled(this ILogger logger, Type viewModelType);

    /// <summary>
    /// Logs that a navigation host cleared its history, such as when its window closed.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="count">The number of pages removed.</param>
    [LoggerMessage(EventId = 29, Level = LogLevel.Debug, Message = "Cleared {Count} pages from history")]
    public static partial void HistoryCleared(this ILogger logger, int count);

    /// <summary>
    /// Logs that Back had no page to close.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="count">The number of pages in history.</param>
    [LoggerMessage(EventId = 30, Level = LogLevel.Debug, Message = "Back has no page to close; history has {Count} pages")]
    public static partial void BackUnavailable(this ILogger logger, int count);

    /// <summary>
    /// Logs that Back dismissed the newest open dialog, such as a message box or an overlay, instead of closing a page.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    [LoggerMessage(EventId = 31, Level = LogLevel.Debug, Message = "Back dismissed the newest open dialog")]
    public static partial void BackDismissedDialog(this ILogger logger);

    /// <summary>
    /// Logs that a handler of a view's Closed event failed.
    /// The exception is then rethrown on the UI thread.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="error">The exception thrown by the handler.</param>
    /// <param name="viewType">The view type.</param>
    [LoggerMessage(EventId = 41, Level = LogLevel.Error, Message = "A Closed handler of {ViewType} failed")]
    public static partial void ClosedHandlerFailed(this ILogger logger, Exception error, Type viewType);
}
