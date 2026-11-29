using System.Collections.Generic;
using HanumanInstitute.MvvmDialogs.Collections;

namespace WinUIGallery.ViewModels;

/// <summary>
/// Shows content dialogs and the framework dialog queue.
/// </summary>
public partial class PromptsTabViewModel(IDialogService dialogs) : ObservableObject
{
    internal INotifyPropertyChanged Owner { get; set; } = null!;
    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    public ICollectionView<MessageBoxButton> ButtonSets { get; } =
        new CollectionView<MessageBoxButton>(Enum.GetValues<MessageBoxButton>())
        {
            CurrentItem = MessageBoxButton.YesNo
        };

    private MessageBoxButton Buttons => ButtonSets.CurrentItem;

    [ObservableProperty]
    public partial bool ShowIcon { get; set; }

    [ObservableProperty]
    public partial bool DefaultToDecline { get; set; }

    [ObservableProperty]
    public partial bool PassOwner { get; set; } = true;

    [RelayCommand]
    private async Task MessageAsync()
    {
        var settings = CreateMessageBox("Message box", "Keep this draft?");
        var dialogOwner = PassOwner ? Owner : null;
        var result = await dialogs.ShowMessageBoxAsync(dialogOwner, settings);
        Message = Describe(result, settings.Button);
    }

    [RelayCommand]
    private async Task ShowTwoInTurnAsync()
    {
        var dialogOwner = PassOwner ? Owner : null;
        var prompts = new[]
        {
            ShowPromptAsync("First", CreateMessageBox("First request", "Keep the first draft?")),
            ShowPromptAsync("Second", CreateMessageBox("Second request", "Keep the second draft?"))
        };
        var results = new List<string>(prompts.Length);
        await foreach (var completed in Task.WhenEach(prompts))
        {
            results.Add(await completed);
            Message = string.Join(" · ", results);
        }

        async Task<string> ShowPromptAsync(string label, MessageBoxSettings settings)
        {
            var result = await dialogs.ShowMessageBoxAsync(dialogOwner, settings);
            return $"{label}: {Describe(result, settings.Button)}";
        }
    }

    private MessageBoxSettings CreateMessageBox(string title, string question) => new()
    {
        Title = title,
        Content = question,
        Button = Buttons,
        Icon = ShowIcon ? MessageBoxImage.Information : MessageBoxImage.None,
        DefaultValue = DefaultToDecline ? (Buttons == MessageBoxButton.OkCancel ? null : false) : true
    };

    private static string Describe(bool? result, MessageBoxButton buttons) =>
        result == true ? (buttons is MessageBoxButton.Ok or MessageBoxButton.OkCancel ? "OK" : "Yes") :
        result == false ? "No" :
        buttons is MessageBoxButton.OkCancel or MessageBoxButton.YesNoCancel ? "Cancel" : "Dismissed";
}
