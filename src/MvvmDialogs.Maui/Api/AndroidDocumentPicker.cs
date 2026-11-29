#if ANDROID
using Android.App;
using Android.Content;
using Android.Provider;
using AndroidX.Activity;
using AndroidX.Activity.Result;
using AndroidX.Activity.Result.Contract;
using AndroidUri = Android.Net.Uri;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

/// <summary>
/// Runs an Android document picker in the activity belonging to the dialog owner.
/// </summary>
internal static class AndroidDocumentPicker
{
    /// <summary>
    /// Launches a document picker and waits for the selected URI.
    /// </summary>
    /// <param name="owner">The page in the activity presenting the picker.</param>
    /// <param name="intent">The document picker intent.</param>
    /// <param name="startLocation">The initial folder, when it is a document-provider URI.</param>
    /// <param name="token">Cancellation when the dialog owner closes.</param>
    /// <returns>The resolver and the selected URI, or a null URI on dismissal.</returns>
    /// <exception cref="InvalidOperationException">The owner's activity cannot launch a document picker.</exception>
    /// <exception cref="OperationCanceledException">The dialog owner closes.</exception>
    internal static async Task<(ContentResolver Resolver, AndroidUri? Uri)> PickAsync(
        Page owner, Intent intent, Uri? startLocation, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (owner.Window?.Handler?.PlatformView is not ComponentActivity activity ||
            activity.IsDestroyed || activity.IsFinishing)
        {
            throw new InvalidOperationException("The document picker requires an open MAUI activity.");
        }

        var resolver = activity.ApplicationContext?.ContentResolver ??
            throw new InvalidOperationException("The activity has no content resolver.");
        if (OperatingSystem.IsAndroidVersionAtLeast(26) &&
            startLocation is { IsAbsoluteUri: true, Scheme: "content" } initialLocation)
        {
            using var initialUri = AndroidUri.Parse(initialLocation.AbsoluteUri);
            intent.PutExtra(DocumentsContract.ExtraInitialUri, initialUri);
        }

        var completion = new TaskCompletionSource<AndroidUri?>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var callback = new PickerResultCallback(completion);
        using var contract = new ActivityResultContracts.StartActivityForResult();
        using var launcher = activity.ActivityResultRegistry.Register(Guid.NewGuid().ToString(), contract, callback);
        try
        {
            launcher.Launch(intent);
            var uri = await completion.Task.WaitAsync(token);
            return (resolver, uri);
        }
        finally
        {
            launcher.Unregister();
        }
    }

    // Receives the native result for this picker registration.
    private class PickerResultCallback(TaskCompletionSource<AndroidUri?> completion) : Java.Lang.Object, IActivityResultCallback
    {
        /// <summary>
        /// Completes the picker with the document URI or dismissal.
        /// </summary>
        /// <param name="result">The native activity result.</param>
        public void OnActivityResult(Java.Lang.Object? result) =>
            completion.TrySetResult(result is ActivityResult { ResultCode: (int)Result.Ok } picked ? picked.Data?.Data : null);
    }
}
#endif
