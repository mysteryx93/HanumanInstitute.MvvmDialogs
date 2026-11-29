# Testing and logging

## Unit tests

Mock `IDialogService` to test what a ViewModel does with a dialog result. `CreateViewModel<T>()` returns a model with known edits. `ShowDialogAsync(owner, model)` returns the result under test. The [Quickstart ViewModel test](../samples/Avalonia/Quickstart.Tests/MainViewModelTests.cs#L13) mocks both calls and verifies that only an accepted dialog adds a name.

To test a custom dialog extension, use a `DialogService` with a mock `IDialogManager` and supply the child ViewModel through `viewModelFactory`. Verify the owner and child passed to `Show` or `ShowDialogAsync`. For `ShowLoadPresetViewAsync`, set the child’s `DialogResult` to `true` and assert that the extension returns its selected preset.

To test a framework dialog extension, pass a mock `IDialogManager` to the platform's `DialogService`. Verify the owner and settings passed to `ShowFrameworkDialogAsync`.

```csharp
var manager = new Mock<IDialogManager>();
var dialogs = new DialogService(manager.Object);
var owner = new MainViewModel(dialogs);

await dialogs.ShowMessageBoxAsync(owner, "Saved.");
manager.Verify(m => m.ShowFrameworkDialogAsync(owner,
    It.Is<MessageBoxSettings>(s => s.Content == "Saved."),
    It.IsAny<Func<object?, string>?>()), Times.Once);
```

## Logger

Pass an `ILogger<DialogManager>` to the platform manager to log dialog calls and results. For Debug output, reference `Microsoft.Extensions.Logging.Debug`. Keep the logger factory alive for the lifetime of the dialog service and dispose it on exit. [Avalonia Gallery](../samples/Avalonia/Gallery/Gallery/Composition.cs) · [WPF Gallery](../samples/Wpf/Gallery/Composition.cs)

```csharp
var loggerFactory = LoggerFactory.Create(builder => builder.AddDebug());
var dialogs = new DialogService(new DialogManager(logger: loggerFactory.CreateLogger<DialogManager>()),
    viewModelFactory: services.GetService);
```

## Threading

Show methods automatically dispatch to the UI thread. `Activate` and `Close` must be called from the UI thread.

In Avalonia and WPF, `UiExtensions.RunUiAsync(() => dialogs.Activate(model))` dispatches the call and returns its result.
