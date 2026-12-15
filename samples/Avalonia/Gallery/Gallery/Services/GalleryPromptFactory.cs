using System.Collections.Generic;
using HanumanInstitute.MvvmDialogs.Avalonia.Fluent;
using HanumanInstitute.MvvmDialogs.Avalonia.MessageBox;

namespace AvaloniaGallery.Services;

/// <summary>
/// Shows message boxes with the presentation that the Prompts tab selects.
/// </summary>
public class GalleryPromptFactory : DialogFactoryBase
{
    private readonly Dictionary<string, IDialogFactory> _messageBoxes;
    private readonly IDialogFactory _standardMessageBox;
    private const string Popup = "MsBox Popup";
    private const string Window = "MsBox Window";

    /// <summary>
    /// Selects the Fluent content dialog.
    /// </summary>
    public const string ContentDialog = "Fluent ContentDialog";

    /// <summary>
    /// Selects the Fluent task dialog.
    /// </summary>
    public const string TaskDialog = "Fluent TaskDialog";

    /// <summary>
    /// Selects the DialogHost overlay examples.
    /// </summary>
    public const string Overlay = "DialogHost";

    public GalleryPromptFactory(IDialogFactory standard, bool navigation)
        : base(standard.AddFluent(FluentMessageBoxType.ContentDialog).AddDialogHost())
    {
        _messageBoxes = new()
        {
            [ContentDialog] = Chain!,
            [TaskDialog] = new FluentDialogFactory(),
            [Popup] = new MessageBoxDialogFactory
            {
                Mode = MessageBoxMode.Popup
            }
        };
        if (!navigation)
        {
            _messageBoxes.Add(
                Window,
                new MessageBoxDialogFactory
                {
                    Mode = MessageBoxMode.Window
                });
        }

        _standardMessageBox = _messageBoxes[navigation ? Popup : Window];
    }

    /// <summary>
    /// Gets the presentations that the Prompts tab offers.
    /// </summary>
    /// <param name="navigation">Whether the app uses navigation, which leaves out the message box window.</param>
    /// <returns>The presentation names.</returns>
    public static IReadOnlyList<string> GetPresentations(bool navigation) =>
        navigation ? [Popup, TaskDialog, ContentDialog, Overlay] : [Window, Popup, TaskDialog, ContentDialog, Overlay];
    public override Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings)
    {
        if (settings is MessageBoxSettings message)
        {
            var factory = message is GalleryMessageBoxSettings selected ? _messageBoxes[selected.Presentation] : _standardMessageBox;
            return factory.ShowDialogAsync(owner, message);
        }

        return base.ShowDialogAsync(owner, settings);
    }
}
