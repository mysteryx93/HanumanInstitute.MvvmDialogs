using System.Collections.Generic;
using HanumanInstitute.MvvmDialogs.Avalonia.Fluent;
using HanumanInstitute.MvvmDialogs.Avalonia.MessageBox;

namespace AvaloniaGallery.Services;

/// <summary>
/// Routes gallery message boxes to the provider selected for the request.
/// </summary>
public class GalleryPromptFactory : DialogFactoryBase
{
    private readonly Dictionary<string, IDialogFactory> _messageBoxes;
    private readonly IDialogFactory _standardMessageBox;
    private const string Popup = "MsBox Popup";
    private const string Window = "MsBox Window";

    // Selects the Fluent content dialog.
    internal const string ContentDialog = "Fluent ContentDialog";

    // Selects the Fluent task dialog.
    internal const string TaskDialog = "Fluent TaskDialog";

    // Selects the DialogHost overlay examples.
    internal const string Overlay = "DialogHost";

    /// <summary>
    /// Configures the available providers for the gallery host.
    /// </summary>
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

    // Gets the presentations supported by the current host.
    internal static IReadOnlyList<string> GetPresentations(bool navigation) =>
        navigation ? [Popup, TaskDialog, ContentDialog, Overlay] : [Window, Popup, TaskDialog, ContentDialog, Overlay];

    /// <inheritdoc />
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
