using System.Linq;
using ReactiveUI.Primitives;

namespace MvvmDialogs.Samples;

/// <summary>
/// A mail folder that can switch to another folder in the same window.
/// </summary>
/// <param name="dialogs">The gallery's dialog service.</param>
/// <param name="title">The folder name, unique within this window's history.</param>
public partial class SiblingPageViewModel(IDialogService dialogs, string title = "Inbox") : ReactiveObject, IAppPage
{
    /// <inheritdoc />
    public string Title { get; } = title;

    /// <summary>
    /// Gets or sets the note that survives while this folder remains in history.
    /// </summary>
    [Reactive]
    public partial string Note { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether switching folders removes this page from history.
    /// </summary>
    [Reactive]
    public partial bool ReplaceCurrent { get; set; }

    /// <summary>
    /// Gets the command that opens the selected folder in this window.
    /// </summary>
    public ReactiveCommand<string, RxVoid> ShowPageCommand => field ??= ReactiveCommand.Create<string>(ShowPage);

    // Reuse an open folder by identity so revisiting it moves its entry to the end.
    private void ShowPage(string folder)
    {
        if (folder == Title || dialogs.GetNavigation(this) is not { } navigation)
        {
            return;
        }
        var page = navigation.History.OfType<SiblingPageViewModel>().FirstOrDefault(x => x.Title == folder)
            ?? new SiblingPageViewModel(dialogs, folder);
        dialogs.Show(this, page, ReplaceCurrent ? NavigationAction.Replace : NavigationAction.Push);
    }
}
