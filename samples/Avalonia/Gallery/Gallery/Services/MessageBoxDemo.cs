using System.Collections.Generic;

namespace MvvmDialogs.Samples;

/// <summary>
/// Compares queued and concurrent message box requests in the Gallery.
/// </summary>
public static class MessageBoxDemo
{
    /// <summary>
    /// Starts both requests before awaiting either result and reports them in completion order.
    /// </summary>
    public static async Task ShowTwoAsync(IDialogService dialogs, INotifyPropertyChanged? owner,
        Func<string, string, MessageBoxSettings> createMessageBox, Action<string> report)
    {
        var first = createMessageBox("First request", "Keep the first draft?");
        var second = createMessageBox("Second request", "Keep the second draft?");
        report(string.Empty);

        // Some platforms still show only one dialog at a time even when the manager allows concurrency.
        Task<string>[] prompts = [ShowPromptAsync("First", first), ShowPromptAsync("Second", second)];
        var results = new List<string>(prompts.Length);
        await foreach (var completed in Task.WhenEach(prompts))
        {
            results.Add(await completed);
            report(string.Join(" → ", results));
        }

        async Task<string> ShowPromptAsync(string label, MessageBoxSettings settings)
        {
            try
            {
                var result = await dialogs.ShowMessageBoxAsync(owner, settings);
                return $"{label}: {Describe(result, settings.Button)}";
            }
            catch (Exception error)
            {
                return $"{label}: {error.Message}";
            }
        }
    }

    /// <summary>
    /// Gets the button label for a message box result.
    /// </summary>
    public static string Describe(bool? result, MessageBoxButton buttons) =>
        result == true ? (buttons is MessageBoxButton.Ok or MessageBoxButton.OkCancel ? "OK" : "Yes") :
        result == false ? "No" :
        buttons is MessageBoxButton.OkCancel or MessageBoxButton.YesNoCancel ? "Cancel" : "Dismissed";
}
