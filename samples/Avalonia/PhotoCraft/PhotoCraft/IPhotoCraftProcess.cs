using System.Text.Json;

namespace MvvmDialogs.Samples.PhotoCraft;

// Controls the process, files, and connection shared by the launcher.
internal interface IPhotoCraftProcess
{
    // Gets whether PhotoCraft can accept control requests.
    bool IsRunning { get; }

    // Gets the directory authorized for export.
    string Files { get; }

    // Starts the process and connects to its control server.
    Task StartAsync();

    // Sends a request to the connected process.
    // The control response.
    Task<JsonElement> CallAsync(string method, object? parameters);

    // Waits for the editor to exit after a quit request.
    Task WaitForExitAsync();

    // Releases the process and its temporary files, stopping it when requested.
    Task ReleaseAsync(bool stopProcess);
}
