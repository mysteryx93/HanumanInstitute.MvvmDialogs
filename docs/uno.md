# MVVM Framework for Uno

Uno and WinUI share the same package, setup, APIs and XAML, so start with the [WinUI guide](winui.md). This page covers what is specific to Uno.

Add a reference to `HanumanInstitute.MvvmDialogs.WinUI`.

The package supports all Uno targets. Desktop, Android, iOS and WebAssembly use its Uno build. A Windows App SDK target, such as `net11.0-windows10.0.19041.0`, uses its native WinUI build. `net11.0-desktop` uses the Uno build even when it runs on Windows.

For WebAssembly, target `net10.0-browserwasm`. WebAssembly runs on Mono, which doesn't support the runtime async used in the library's .NET 11 builds. Use .NET 10 for any other target that runs on Mono.

## Pickers and browser downloads

The Windows App SDK target uses WinUI's pickers.

`DialogFactory.RegisterFileTypes` applies to all Uno pickers in the process. Use `UnoDialogStorageFile.Source` or `UnoDialogStorageFolder.Source` to access the underlying storage item.

On WebAssembly, `ShowSaveFileDialogAsync` gives your app a file to write. If the browser supports direct file access, the user chooses where to save before your app writes. Otherwise, the browser starts a download when your app calls `CompleteUpdatesAsync`.

Use the same code in both cases. Here `file` is the `UnoDialogStorageFile` returned by the save dialog.

```csharp
CachedFileManager.DeferUpdates(file.Source);
await using (var stream = await file.OpenWriteAsync())
{
    await stream.WriteAsync("Hello, world!"u8.ToArray());
}
await CachedFileManager.CompleteUpdatesAsync(file.Source);
```

## Demos

The Uno demos build the matching WinUI sources for Desktop, Android, iOS and WebAssembly. The WinUI projects are the Windows targets.

[Quickstart](../samples/Uno/Quickstart): Simple input dialog (CommunityToolkit.Mvvm, StrongViewLocator).

[Gallery](../samples/Uno/Gallery): Dialogs, close confirmation, prompts, and pickers (ReactiveUI, GeneratedViewLocator).

[Workspace](../samples/Uno/Workspace): Document tabs and tool panels with WorkspaceCollectionView (ReactiveUI, StrongViewLocator).

[PhotoCraft](../samples/Uno/PhotoCraft): Control PhotoCraft canvases through a custom IView (ReactiveUI, GeneratedViewLocator).
