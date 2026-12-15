using System.Text.Json;

namespace MvvmDialogs.Samples.PhotoCraft;

/// <summary>
/// Controls the process, files, and connection shared by the launcher.
/// </summary>
public interface IPhotoCraftProcess
{
    /// <summary>
    /// Gets whether PhotoCraft can accept control requests.
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// Gets the directory authorized for export.
    /// </summary>
    string Files { get; }

    /// <summary>
    /// Starts the process and connects to its control server.
    /// </summary>
    Task StartAsync();

    /// <summary>
    /// Sends a request to the connected process.
    /// </summary>
    /// <returns>The response from PhotoCraft.</returns>
    Task<JsonElement> CallAsync(string method, object? parameters);

    /// <summary>
    /// Waits for the editor to exit after a quit request.
    /// </summary>
    Task WaitForExitAsync();

    /// <summary>
    /// Releases the process and its temporary files, stopping it when requested.
    /// </summary>
    Task ReleaseAsync(bool stopProcess);
}
