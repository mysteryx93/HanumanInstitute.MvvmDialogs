using HanumanInstitute.MvvmDialogs.Collections;
using MvvmDialogs.Samples;

namespace WpfGallery.ViewModels;

/// <summary>
/// The Prompts tab, which shows message boxes and other prompts.
/// </summary>
public partial class PromptsTabViewModel(IDialogService dialogs) : ReactiveObject
{
    /// <summary>
    /// Gets or sets the main view model, which owns the dialogs that this tab opens.
    /// </summary>
    public INotifyPropertyChanged Owner { get; set; } = null!;
    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    public IDialogManager DialogManager => dialogs.DialogManager;

    public ICollectionView<MessageBoxButton> ButtonSets { get; } =
        new CollectionView<MessageBoxButton>(Enum.GetValues<MessageBoxButton>())
        {
            CurrentItem = MessageBoxButton.YesNo
        };

    private MessageBoxButton Buttons => ButtonSets.CurrentItem;

    [Reactive]
    public partial bool ShowIcon { get; set; }

    [Reactive]
    public partial bool DefaultToDecline { get; set; }

    [Reactive]
    public partial bool PassOwner { get; set; } = true;

    [Reactive]
    public partial bool Synchronous { get; set; }

    [ReactiveCommand]
    private async Task MessageAsync()
    {
        var settings = CreateMessageBox("Message box", "Keep this draft?");
        var dialogOwner = PassOwner ? Owner : null;
        var result = Synchronous ? dialogs.ShowMessageBox(dialogOwner, settings) : await dialogs.ShowMessageBoxAsync(dialogOwner, settings);
        Message = MessageBoxDemo.Describe(result, settings.Button);
    }

    [ReactiveCommand]
    private Task ShowTwoAsync() =>
        MessageBoxDemo.ShowTwoAsync(dialogs, PassOwner ? Owner : null, CreateMessageBox, result => Message = result);

    private MessageBoxSettings CreateMessageBox(string title, string question) => new()
    {
        Title = title,
        Content = question,
        Button = Buttons,
        Icon = ShowIcon ? MessageBoxImage.Information : MessageBoxImage.None,
        DefaultValue = DefaultToDecline ? (Buttons == MessageBoxButton.OkCancel ? null : false) : true
    };
}
