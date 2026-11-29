namespace HanumanInstitute.MvvmDialogs.Maui.Toolkit;

/// <summary>
/// Presents CommunityToolkit.Maui popups through the MAUI dialog service.
/// </summary>
public static class DialogServiceExtensions
{
    /// <summary>
    /// Shows a view-model-driven popup in the owner's window.
    /// </summary>
    /// <param name="service">The dialog service configured with the Toolkit factory.</param>
    /// <param name="ownerViewModel">The registered view model of the owner.</param>
    /// <param name="viewModel">The model mapped to the MAUI view displayed in the popup.</param>
    /// <param name="options">Optional Toolkit appearance and dismissal settings.</param>
    /// <returns>The model's result on request to close, or null on native dismissal.</returns>
    /// <exception cref="OperationCanceledException">The owner or its window closed while the popup was pending.</exception>
    public static async Task<bool?> ShowPopupAsync(
        this IDialogService service,
        INotifyPropertyChanged ownerViewModel,
        IModalDialogViewModel viewModel,
        IPopupOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(ownerViewModel);
        ArgumentNullException.ThrowIfNull(viewModel);
        return (bool?)await service.DialogManager.ShowFrameworkDialogAsync(ownerViewModel, new PopupSettings(viewModel, options));
    }
}
