using HanumanInstitute.MvvmDialogs.FileSystem;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using Ookii.Dialogs.Wpf;

namespace WpfOokiiFolderPicker;

public class OokiiFolderDialogFactory(IDialogFactory chain) : DialogFactorySyncBase(chain)
{
    public override async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings is OpenFolderDialogSettings { AllowMultiple: not true } folder
            ? await Application.Current.Dispatcher.InvokeAsync(() => PickFolder(owner, folder))
            : await base.ShowDialogAsync(owner, settings);

    public override object? ShowDialog<TSettings>(IView? owner, TSettings settings) =>
        settings is OpenFolderDialogSettings { AllowMultiple: not true } folder ? PickFolder(owner, folder) : base.ShowDialog(owner, settings);

    // Wraps the selected native path in the storage interface expected by the service.
    private static IDialogStorageFolder[] PickFolder(IView? owner, OpenFolderDialogSettings settings)
    {
        var dialog = new VistaFolderBrowserDialog
        {
            Description = settings.Title,
            SelectedPath = settings.SuggestedStartLocation?.LocalPath ?? string.Empty
        };
        var result = owner == null ? dialog.ShowDialog() : dialog.ShowDialog((Window)owner.RefObj);
        return result == true ? [new DesktopDialogStorageFolder(dialog.SelectedPath)] : [];
    }
}
