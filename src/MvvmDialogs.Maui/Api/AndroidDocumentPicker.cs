#if ANDROID
using Android.App;
using Android.Content;
using Android.Provider;
using AndroidX.Activity;
using AndroidX.Activity.Result;
using AndroidX.Activity.Result.Contract;
using AndroidUri = Android.Net.Uri;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

// Runs an Android document picker in the activity belonging to the dialog owner.
internal static class AndroidDocumentPicker
{
    // Launches a document picker and waits for the selected URI.
    // The page in the activity presenting the picker.
    // The document picker intent.
    // The initial folder, when it is a document-provider URI.
    // Cancellation when the dialog owner closes.
    // The resolver and the selected URI, or a null URI on dismissal.
    // The owner's activity cannot launch a document picker.
    // The dialog owner closes.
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
        // Completes the picker with the document URI or dismissal.
        // The native activity result.
        public void OnActivityResult(Java.Lang.Object? result) =>
            completion.TrySetResult(result is ActivityResult { ResultCode: (int)Result.Ok } picked ? picked.Data?.Data : null);
    }
}
#endif
