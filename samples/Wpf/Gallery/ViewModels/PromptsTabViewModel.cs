using System.Collections.Generic;
using HanumanInstitute.MvvmDialogs.Collections;

namespace WpfGallery.ViewModels;

/// <summary>
/// Shows native message boxes and the framework dialog queue.
/// </summary>
public partial class PromptsTabViewModel(IDialogService dialogs) : ReactiveObject
{
    internal INotifyPropertyChanged Owner { get; set; } = null!;
    [Reactive]
    public partial string Message { get; set; } = string.Empty;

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
        Message = Describe(result, settings.Button);
    }

    [ReactiveCommand]
    private Task ShowTwoInTurnAsync() => ShowTwoAsync(concurrent: false);

    [ReactiveCommand]
    private Task ShowTwoTogetherAsync() => ShowTwoAsync(concurrent: true);

    private async Task ShowTwoAsync(bool concurrent)
    {
        var firstSettings = CreateMessageBox("First request", "Keep the first draft?");
        var secondSettings = CreateMessageBox("Second request", "Keep the second draft?");
        var dialogOwner = PassOwner ? Owner : null;
        Message = string.Empty;
        var manager = dialogs.DialogManager;
        var previous = manager.AllowConcurrentDialogs;
        Task<string>[] prompts;
        manager.AllowConcurrentDialogs = concurrent;
        try
        {
            prompts = [ShowPromptAsync("First", firstSettings), ShowPromptAsync("Second", secondSettings)];
        }
        finally
        {
            manager.AllowConcurrentDialogs = previous;
        }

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
