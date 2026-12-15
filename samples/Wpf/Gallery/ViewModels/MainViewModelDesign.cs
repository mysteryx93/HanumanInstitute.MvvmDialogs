namespace WpfGallery.ViewModels;

/// <summary>
/// Shows the main view in the designer with the design-time tabs.
/// </summary>
public partial class MainViewModelDesign()
    : MainViewModel(DesignData.Dialogs, DesignData.FileDialogs, DesignData.Prompts);
