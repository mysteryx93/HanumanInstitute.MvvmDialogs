namespace HanumanInstitute.MvvmDialogs.Maui.Toolkit;

// Carries a popup model and its native presentation options through the dialog factory.
internal class PopupSettings(IModalDialogViewModel viewModel, IPopupOptions? options) : DialogSettingsBase
{
    internal IModalDialogViewModel ViewModel { get; } = viewModel;
    internal IPopupOptions? Options { get; } = options;
}
