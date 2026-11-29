#if IOS || MACCATALYST
using System.Runtime.ExceptionServices;
using Foundation;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

/// <summary>
/// Keeps a selected folder's security scope available to its descendants.
/// </summary>
internal class AppleStorageLocation
{
    private readonly NSUrl _scope;
    private readonly string _path;

    /// <summary>
    /// Wraps the security-scoped URL returned for a selected folder.
    /// </summary>
    /// <param name="url">The selected folder URL.</param>
    /// <exception cref="IOException">The picker did not return a filesystem URL.</exception>
    internal AppleStorageLocation(NSUrl url) : this(url, GetPath(url), null) { }

    // Descendants keep the original scope alive independently of their parent wrapper.
    private AppleStorageLocation(NSUrl scope, string path, AppleStorageLocation? parent)
    {
        _scope = scope;
        _path = path;
        Parent = parent;
    }

    /// <summary>
    /// Gets the provider item's URL.
    /// </summary>
    internal Uri Path => new(_path);

    /// <summary>
    /// Gets the item's display name.
    /// </summary>
    internal string Name => System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(_path));

    /// <summary>
    /// Gets the parent within the selected folder.
    /// </summary>
    internal AppleStorageLocation? Parent { get; }

    /// <summary>
    /// Resolves one child name inside the selected folder's scope.
    /// </summary>
    /// <param name="name">One filename or folder name.</param>
    /// <returns>The child location.</returns>
    /// <exception cref="ArgumentException">The name is not a single path component.</exception>
    internal AppleStorageLocation Child(string name)
    {
        if (string.IsNullOrEmpty(name) || name is "." or ".." || name.IndexOfAny(['/', '\0']) >= 0)
        {
            throw new ArgumentException("A single filename or folder name is required.", nameof(name));
        }
        return new(_scope, System.IO.Path.Combine(_path, name), this);
    }

    /// <summary>
    /// Runs an operation with the selected folder's security scope active.
    /// </summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="operation">The action to run with the item's path.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="UnauthorizedAccessException">The security-scoped folder is unavailable.</exception>
    internal T Access<T>(Func<string, T> operation)
    {
        if (!_scope.StartAccessingSecurityScopedResource())
        {
            throw new UnauthorizedAccessException("The selected folder could not be accessed.");
        }
        try
        {
            return operation(_path);
        }
        finally
        {
            _scope.StopAccessingSecurityScopedResource();
        }
    }

    /// <summary>
    /// Reads an item while the provider holds a coordinated read.
    /// </summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="read">The action to run with the coordinated path.</param>
    /// <returns>The operation result.</returns>
    internal T Read<T>(Func<string, T> read) => Coordinate(read, null);

    /// <summary>
    /// Changes an item while the provider holds a coordinated write.
    /// </summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="options">The file coordination options for the change.</param>
    /// <param name="write">The action to run with the coordinated path.</param>
    /// <returns>The operation result.</returns>
    internal T Write<T>(NSFileCoordinatorWritingOptions options, Func<string, T> write) => Coordinate(write, options);

    // Captures managed failures within the native callback and surfaces them after coordination completes.
    private T Coordinate<T>(Func<string, T> operation, NSFileCoordinatorWritingOptions? options) => Access(path =>
    {
        using var coordinator = new NSFileCoordinator();
        using var target = NSUrl.CreateFileUrl(path, Directory.Exists(path));
        T result = default!;
        ExceptionDispatchInfo? failure = null;
        NSError? error;
        if (options.HasValue)
        {
            coordinator.CoordinateWrite(target, options.Value, out error, Perform);
        }
        else
        {
            coordinator.CoordinateRead(target, 0, out error, Perform);
        }
        failure?.Throw();
        return error == null ? result : throw new NSErrorException(error);

        void Perform(NSUrl url)
        {
            try
            {
                result = operation(GetPath(url));
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
        }
    });

    // Resolves the system path held by a picker or coordinator URL.
    private static string GetPath(NSUrl url) => url.Path ?? throw new IOException("The file provider did not supply a path.");
}
#endif
