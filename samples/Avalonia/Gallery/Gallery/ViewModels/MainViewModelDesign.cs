namespace AvaloniaGallery.ViewModels;

/// <summary>
/// Shows the main view in the designer with the design-time tabs.
/// </summary>
public class MainViewModelDesign()
    : MainViewModel(Composition.Get<IDialogService>(), DesignData.Dialogs, DesignData.FileDialogs, DesignData.Prompts);
