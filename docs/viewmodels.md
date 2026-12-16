# ViewModels

Implement `INotifyPropertyChanged` on the ViewModel.

To map with a View, see [ViewLocator](viewlocator.md)  
To open dialogs, see [Dialogs](dialogs.md)  
To display a list, see [CollectionView](collectionview.md)

## Modal dialog result

Implement `IModalDialogViewModel` for a dialog opened with `ShowDialogAsync`.

bool? **DialogResult** returns `true` for acceptance, `false` for an explicit cancel, or `null` for dismissal without a result. The caller can read edited fields from the same ViewModel after acceptance.

Set `DialogResult` before raising `ICloseable.RequestClose` from the dialog's Accept or Cancel command.

```csharp
public bool? DialogResult { get; private set; }
public event EventHandler? RequestClose;

private void Complete(bool accepted)
{
    DialogResult = accepted;
    RequestClose?.Invoke(this, EventArgs.Empty);
}
```

## View lifecycle

Use the lifecycle interfaces below for callbacks and requests on the View.

Open the main ViewModel through `IDialogService.Show` to receive these callbacks. In MAUI, the [startup setup](maui.md) does this for you. In single-page navigation, the [ViewLocator](viewlocator.md) determines whether a child opens as a page or popup.

In page navigation, an opening lasts from when the ViewModel enters a window's history until it leaves it. `OnLoaded` runs as it enters and `OnClosed` as it leaves. Showing, activating, covering or revealing it within the history raises neither.

void **IViewLoaded.OnLoaded()**: Runs when the ViewModel is first presented. Returning to a page or recreating its view continues the same opening. Closing and reopening the same ViewModel instance runs the callback again. The ViewModel can close itself from this callback, such as when its data fails to load or the user signed out; the previous page stays in place. To report a failure to the caller of `Show` or `ShowAsync` instead, throw from the callback.

void **IViewClosing.OnClosing(CancelEventArgs e)**: Leave `e.Cancel` as `false` to approve closure, or set it to `true` to run `OnClosingAsync`.

Task **IViewClosing.OnClosingAsync(CancelEventArgs e)**: Set `e.Cancel = false` to approve closure. Leave it `true` to keep the view open.

void **IViewClosed.OnClosed()**: Runs after the view closes. Use it to release resources or unregister listeners.

event **IActivable.RequestActivate**: Asks the host to activate the view when raised.

event **ICloseable.RequestClose**: Asks the host to close the view when raised.

This example asks for confirmation when there are unsaved changes. Yes approves the request. No keeps the view open.

```csharp
public void OnClosing(CancelEventArgs e) => e.Cancel = HasUnsavedChanges;

public async Task OnClosingAsync(CancelEventArgs e)
{
    e.Cancel = await dialogs.ShowMessageBoxAsync(this, "Discard changes?", "Close",
        MessageBoxButton.YesNo, defaultResult: false) != true;
}
```
This example applies to managed windows and navigation pages. For a popup, show the confirmation inside the open popup to avoid a stall.

When [WorkspaceCollectionView](collectionview.md) invokes a tab’s close callback, pass the containing window or navigation page’s registered view model as the first argument to `ShowMessageBoxAsync`.

### CloseCoordinator

When you close a view that owns other views, the dialog manager asks the child views to close before asking their owner. Each ViewModel can veto through `IViewClosing`. The window's Close button follows the same process as `dialogService.Close(viewModel)` where the platform supports it.

In page navigation, the dialog manager gets approval from all affected pages before removing any. Child windows in WPF and Avalonia close one at a time after approval, so a veto leaves the remaining windows open. In Avalonia, child windows participate when the owner's `ClosingBehavior` is `OwnerAndChildWindows`.

For example, a window with document tabs can let each tab save changes or veto the close. If the tabs use `WorkspaceCollectionView`, use `e.Cancel = !await Documents.RequestCloseAllAsync()` in the containing ViewModel's `OnClosingAsync`.

## Custom views

Use a [data template](templates.md) to display a ViewModel as content inside an existing view, such as a settings panel inside a window.

Use [WorkspaceCollectionView](collectionview.md) to manage ViewModel lifecycle and close vetoes for document tabs bound through `ItemsSource`. `Add` starts the lifecycle, `RequestCloseAsync` asks the ViewModel to close, and a data template renders the tab's content.

Implement `IView` when the dialog service needs to open, activate, or close a custom host. Register the adapter with `RegisterCustom<TViewModel, TView>()`. Use the factory overload when the adapter needs constructor arguments.

Bind document tabs and tool panels to workspace collections in the [Workspace demo](../samples/Avalonia/Workspace). The [PhotoCraft demo](../samples/Avalonia/PhotoCraft) uses a custom `IView` to control an external editor.
