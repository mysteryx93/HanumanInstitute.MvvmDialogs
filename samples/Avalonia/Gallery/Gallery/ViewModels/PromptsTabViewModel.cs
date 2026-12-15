using AvaloniaGallery.Services;
using FluentAvalonia.UI.Controls;
using HanumanInstitute.MvvmDialogs.Collections;
using MvvmDialogs.Samples;
using ReactiveUI.Binding;

namespace AvaloniaGallery.ViewModels;

/// <summary>
/// The Prompts tab, which shows message boxes and other prompts.
/// </summary>
public partial class PromptsTabViewModel : ReactiveObject
{
    private readonly IDialogService _dialogs;

    /// <summary>
    /// Gets or sets the main view model, which owns the dialogs that this tab opens.
    /// </summary>
    public MainViewModel Owner { get; set; } = null!;

    public PromptsTabViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        Presentations = new CollectionView<string>(
            GalleryPromptFactory.GetPresentations(
                (dialogs.DialogManager as DialogManager)?.UsesNavigation == true));
        Presentations.WhenAnyValue(x => x.CurrentItem).Subscribe(_ =>
        {
            this.RaisePropertyChanged(nameof(SupportsIcon));
            this.RaisePropertyChanged(nameof(HasDialogHost));
            this.RaisePropertyChanged(nameof(HasCustomContent));
        });
    }

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    public IDialogManager DialogManager => _dialogs.DialogManager;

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

    [ReactiveCommand]
    private async Task MessageAsync()
    {
        var settings = CreateMessageBox("Message box", "Keep this draft?");
        Message = MessageBoxDemo.Describe(await _dialogs.ShowMessageBoxAsync(Owner, settings), settings.Button);
    }

    // Collects a text value through the selected presentation.
    [ReactiveCommand]
    private Task CollectTextAsync() =>
        HasDialogHost ? CollectOverlayTextAsync() : ShowsContentDialog ? ShowContentAsync() : ShowTaskAsync();

    [ReactiveCommand]
    private Task OverlayTextAsync() => ShowOverlayAsync("Click outside the overlay to dismiss.");

    [ReactiveCommand]
    private Task OverlayModelAsync() => ShowOverlayAsync(_dialogs.CreateViewModel<OverlayViewModel>());

    [ReactiveCommand]
    private Task ShowTwoAsync() =>
        MessageBoxDemo.ShowTwoAsync(_dialogs, Owner, CreateMessageBox, result => Message = result);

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
}
