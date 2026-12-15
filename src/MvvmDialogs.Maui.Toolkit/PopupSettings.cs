namespace HanumanInstitute.MvvmDialogs.Maui.Toolkit;

/// <summary>
/// Carries a popup ViewModel and its native presentation options through the dialog factory.
/// </summary>
/// <param name="viewModel">The popup ViewModel.</param>
/// <param name="options">The Toolkit appearance and dismissal options.</param>
public class PopupSettings(IModalDialogViewModel viewModel, IPopupOptions? options) : DialogSettingsBase
{
    /// <summary>
    /// Gets the popup ViewModel.
    /// </summary>
    public IModalDialogViewModel ViewModel { get; } = viewModel;

    /// <summary>
    /// Gets the Toolkit appearance and dismissal options.
    /// </summary>
    public IPopupOptions? Options { get; } = options;
}
