#if IOS || MACCATALYST
namespace HanumanInstitute.MvvmDialogs.Maui.Api;

/// <summary>
/// Buffers writes locally until the stream can be committed under Apple file coordination.
/// </summary>
internal class AppleSaveStream(AppleDialogStorageFile destination) : FileStream(
    System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N")), FileMode.CreateNew,
    FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.DeleteOnClose)
{
    private bool _closed;

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (disposing && !_closed)
            {
                _closed = true;
                Position = 0;
                destination.Commit(this);
            }
        }
        finally
        {
            base.Dispose(disposing);
        }
    }

    /// <inheritdoc />
    public override ValueTask DisposeAsync() => new(Task.Run(Dispose));
}
#endif
