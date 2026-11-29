using System.Windows.Forms;
using HanumanInstitute.MvvmDialogs.FileSystem;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using Ookii.Dialogs.WinForms;

namespace OokiiFolderPicker;

/// <summary>
/// Selects a folder through the Windows Vista dialog and returns a storage item.
/// </summary>
public class OokiiFolderDialogFactory(IDialogFactory chain) : DialogFactoryBase(chain)
{
    /// <inheritdoc />
    public override async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings is OpenFolderDialogSettings { AllowMultiple: not true } folder
            ? await UiExtensions.RunUiAsync(() => PickFolder(owner, folder))
            : await base.ShowDialogAsync(owner, settings);

    // Uses the Avalonia owner's native handle to keep the picker modal to its window.
    private static IDialogStorageFolder[] PickFolder(IView? owner, OpenFolderDialogSettings settings)
    {
        using var dialog = new VistaFolderBrowserDialog();
        dialog.Description = settings.Title;
        dialog.SelectedPath = settings.SuggestedStartLocation?.LocalPath ?? string.Empty;
        var handle = TopLevel.GetTopLevel(owner.GetOverlayOwner())?.TryGetPlatformHandle()?.Handle;
        var accepted = handle.HasValue
            ? dialog.ShowDialog(handle.Value) == true
            : dialog.ShowDialog() == DialogResult.OK;
        return accepted ? [new DesktopDialogStorageFolder(dialog.SelectedPath!)] : [];
    }
}
