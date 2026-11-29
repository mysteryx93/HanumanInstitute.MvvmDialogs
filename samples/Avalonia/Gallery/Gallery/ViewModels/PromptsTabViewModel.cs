using System.Collections.Generic;
using AvaloniaGallery.Services;
using FluentAvalonia.UI.Controls;
using HanumanInstitute.MvvmDialogs.Collections;

namespace AvaloniaGallery.ViewModels;

/// <summary>
/// Supplies the gallery's prompts tab.
/// </summary>
public partial class PromptsTabViewModel : ReactiveObject
{
    private readonly IDialogService _dialogs;

    internal MainViewModel Owner { get; set; } = null!;

    public PromptsTabViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        Presentations = new CollectionView<string>(
            GalleryPromptFactory.GetPresentations(
                (dialogs.DialogManager as DialogManager)?.NavigationManager != null));
        Presentations.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(Presentations.CurrentItem))
            {
                this.RaisePropertyChanged(nameof(SupportsIcon));
                this.RaisePropertyChanged(nameof(HasDialogHost));
                this.RaisePropertyChanged(nameof(HasCustomContent));
            }
        };
        ShowMessage = ReactiveCommand.CreateFromTask(ShowMessageAsync);
        Queue = ReactiveCommand.CreateFromTask(() => ShowTwoAsync(concurrent: false));
        ShowTogether = ReactiveCommand.CreateFromTask(() => ShowTwoAsync(concurrent: true));
        CollectText = ReactiveCommand.CreateFromTask(() => HasDialogHost ? CollectOverlayTextAsync() :
            ShowsContentDialog ? ShowContentAsync() : ShowTaskAsync());
        OverlayText = ReactiveCommand.CreateFromTask(() => ShowOverlayAsync("Click outside the overlay to dismiss."));
        OverlayModel = ReactiveCommand.CreateFromTask(() => ShowOverlayAsync(_dialogs.CreateViewModel<OverlayViewModel>()));
    }

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    public ICollectionView<string> Presentations { get; }

    private string Presentation => Presentations.CurrentItem ?? Presentations[0];

    private bool ShowsContentDialog => Presentation == GalleryPromptFactory.ContentDialog;

    public bool SupportsIcon => !ShowsContentDialog && !HasDialogHost;

    public bool HasDialogHost => Presentation == GalleryPromptFactory.Overlay;

    public bool HasCustomContent => ShowsContentDialog || Presentation == GalleryPromptFactory.TaskDialog || HasDialogHost;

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

    public RxCommandVoid ShowMessage { get; }
    public RxCommandVoid Queue { get; }
    public RxCommandVoid ShowTogether { get; }
    public RxCommandVoid CollectText { get; }
    public RxCommandVoid OverlayText { get; }
    public RxCommandVoid OverlayModel { get; }

    private async Task ShowMessageAsync()
    {
        var settings = CreateMessageBox("Message box", "Keep this draft?");
        Message = Describe(await _dialogs.ShowMessageBoxAsync(Owner, settings), settings.Button);
    }

    // The manager captures the concurrency policy when each request starts.
    private async Task ShowTwoAsync(bool concurrent)
    {
        var firstSettings = CreateMessageBox("First request", "Keep the first draft?");
        var secondSettings = CreateMessageBox("Second request", "Keep the second draft?");
        Message = string.Empty;
        var manager = _dialogs.DialogManager;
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
            var result = await _dialogs.ShowMessageBoxAsync(Owner, settings);
            return $"{label}: {Describe(result, settings.Button)}";
        }
    }

    private GalleryMessageBoxSettings CreateMessageBox(string title, string question) => new(Presentation)
    {
        Title = title,
        Content = question,
        Button = Buttons,
        Icon = ShowIcon && SupportsIcon ? MessageBoxImage.Information : MessageBoxImage.None,
        DefaultValue = DefaultToDecline ? (Buttons == MessageBoxButton.OkCancel ? null : false) : true
    };

    private async Task ShowContentAsync()
    {
        var model = _dialogs.CreateViewModel<PromptViewModel>();
        var result = await _dialogs.ShowContentDialogAsync(
            Owner,
            new(model)
            {
                Title = "Fluent content dialog",
                PrimaryButtonText = "Accept",
                CloseButtonText = "Cancel"
            });
        ReportPrompt(result.ToString(), result == FAContentDialogResult.Primary, model);
    }

    private async Task ShowTaskAsync()
    {
        var model = _dialogs.CreateViewModel<PromptViewModel>();
        var result = await _dialogs.ShowTaskDialogAsync(
            Owner,
            new(model)
            {
                Header = "Fluent task dialog",
                Buttons = [FATaskDialogButton.OKButton, FATaskDialogButton.CancelButton]
            });
        ReportPrompt(result.ToString(), result == FATaskDialogStandardResult.OK, model);
    }

    private void ReportPrompt(string result, bool accepted, PromptViewModel model) =>
        Message = accepted ? $"{result}: {model.Text}" : result;

    private Task CollectOverlayTextAsync()
    {
        var model = _dialogs.CreateViewModel<OverlayViewModel>();
        model.CollectsText = true;
        return ShowOverlayAsync(model);
    }

    private async Task ShowOverlayAsync(object content)
    {
        var result = await _dialogs.ShowDialogHostAsync(
            Owner,
            new(content)
            {
                CloseOnClickAway = true,
                CloseOnClickAwayParameter = "Click away"
            });
        Message = $"DialogHost dismissed: {result ?? "closed"}";
    }

    private static string Describe(bool? result, MessageBoxButton buttons) =>
        result == true ? (buttons is MessageBoxButton.Ok or MessageBoxButton.OkCancel ? "OK" : "Yes") :
        result == false ? "No" :
        buttons is MessageBoxButton.OkCancel or MessageBoxButton.YesNoCancel ? "Cancel" : "Dismissed";
}
