using HanumanInstitute.MvvmDialogs.FileSystem;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using Ookii.Dialogs.Wpf;

namespace WpfOokiiFolderPicker;

public class OokiiFolderDialogFactory(IDialogFactory chain) : DialogFactoryBase(chain)
{
    public override async Task<object?> ShowDialogAsync<TSettings>(ViewWrapper? owner, TSettings settings) =>
        settings is OpenFolderDialogSettings { AllowMultiple: not true } folder
            ? await UiExtensions.RunUiAsync(() => PickFolder(owner, folder))
            : await base.ShowDialogAsync(owner, settings);
    public override object? ShowDialog<TSettings>(ViewWrapper? owner, TSettings settings) =>
        settings is OpenFolderDialogSettings { AllowMultiple: not true } folder ? PickFolder(owner, folder) : base.ShowDialog(owner, settings);

    // Wraps the selected native path in the storage interface expected by the service.
    private static IDialogStorageFolder[] PickFolder(ViewWrapper? owner, OpenFolderDialogSettings settings)
    {
        var dialog = new VistaFolderBrowserDialog
        {
            Description = settings.Title,
            SelectedPath = settings.SuggestedStartLocation?.LocalPath ?? string.Empty
        };
        var result = owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner.Ref);
        return result == true ? [new DesktopDialogStorageFolder(dialog.SelectedPath)] : [];
    }
}
