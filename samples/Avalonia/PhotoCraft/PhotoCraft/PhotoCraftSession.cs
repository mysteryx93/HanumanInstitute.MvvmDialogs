using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace MvvmDialogs.Samples.PhotoCraft;

/// <summary>
/// Serializes requests and monitors the canvases in one PhotoCraft process.
/// </summary>
public class PhotoCraftSession(IPhotoCraftProcess process)
{
    private readonly SemaphoreSlim _access = new(1);
    private readonly HashSet<PhotoCraftDocument> _documents = [];
    private bool _monitoring;

    internal int Generation { get; private set; }
    internal string Files => process.Files;
    internal bool IsRunning => process.IsRunning;

    // Connects the control endpoint if the workspace has no live editor.
    public async Task EnsureStartedAsync()
    {
        if (IsRunning)
        {
            return;
        }

        await process.ReleaseAsync(stopProcess: false);
        try
        {
            await process.StartAsync();
            Generation++;
        }
        catch
        {
            await process.ReleaseAsync(stopProcess: true);
            throw;
        }
    }

    // Runs a group of requests without interleaving other launcher tabs.
    public async Task<T> WithAccessAsync<T>(Func<Task<T>> operation)
    {
        await _access.WaitAsync();
        try
        {
            return await operation();
        }
        finally
        {
            _access.Release();
        }
    }

    // Executes a PhotoCraft engine command through the shared control endpoint.
    public Task<JsonElement> ExecuteAsync(string command, object? parameters = null) =>
        CallAsync(
            "engine.execute",
            new
            {
                command,
                @params = parameters ?? new
                {
                }
            });

    // Runs steps in a temporary action created for this invocation.
    // PhotoCraft reports that a step failed.
    public async Task PlayActionAsync(string description, bool singleUndo, PhotoCraftDocument? target, params (string Command, object Parameters)[] steps)
    {
        var name = $"MvvmDialogs {description} {Guid.NewGuid():N}";
        var action = new
        {
            action = name
        };
        var changeHistory = singleUndo && !(await ExecuteAsync("actions.setPlayback")).GetProperty("singleState").GetBoolean();
        await ExecuteAsync(
            "actions.record",
            new
            {
                name
            });
        try
        {
            await ExecuteAsync("actions.stop");
            foreach (var (command, parameters) in steps)
            {
                await ExecuteAsync(
                    "actions.insert",
                    new
                    {
                        action = name,
                        id = command,
                        @params = parameters
                    });
            }
            try
            {
                if (changeHistory)
                {
                    await ExecuteAsync(
                        "actions.setHistory",
                        new
                        {
                            singleState = true
                        });
                }
                if (target != null)
                {
                    await target.VerifyActiveAsync();
                }
                var result = await ExecuteAsync("actions.play", action);
                if (result.TryGetProperty("failed", out var failed))
                {
                    throw new IOException(failed.GetProperty("error").GetString());
                }
            }
            finally
            {
                if (changeHistory)
                {
                    await ExecuteAsync(
                        "actions.setHistory",
                        new
                        {
                            singleState = false
                        });
                }
            }
        }
        finally
        {
            await ExecuteAsync("actions.delete", action);
        }
    }

    // Sends a desktop control request to the connected editor.
    public Task<JsonElement> CallAsync(string method, object? parameters = null) => process.CallAsync(method, parameters);

    // Registers a canvas with the session's shared membership poll.
    internal void Track(PhotoCraftDocument document)
    {
        _documents.Add(document);
        if (!_monitoring)
        {
            _monitoring = true;
            _ = MonitorAsync();
        }
    }

    // Stops monitoring a canvas that is closed or whose identity was lost.
    internal void Untrack(PhotoCraftDocument document) => _documents.Remove(document);

    // Reads open tab membership once for a group of identity checks.
    internal async Task<PhotoCraftMembership> ReadMembershipAsync()
    {
        var documents = IsRunning ? (await ExecuteAsync("session.inspect")).GetProperty("documents") : default;
        return new(this, documents);
    }

    // Wait between polls and serialize each snapshot with the launcher commands.
    private async Task MonitorAsync()
    {
        do
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
        } while (await WithAccessAsync(PollAsync));
    }

    // Resolve all tracked canvases against the same membership and inspection cache.
    private async Task<bool> PollAsync()
    {
        if (_documents.Count != 0)
        {
            try
            {
                var membership = await ReadMembershipAsync();
                foreach (var document in _documents.ToArray())
                {
                    if (await document.FindAsync(membership) == null)
                    {
                        document.Disconnect();
                    }
                }
                await ReleaseIfEmptyAsync(membership.Count);
            }
            catch (Exception error)
            {
                foreach (var document in _documents.ToArray())
                {
                    document.ReportMonitoringError(error.Message);
                }
            }
        }
        return _monitoring = _documents.Count != 0;
    }

    // Releases an ended process or quits once its last canvas is closed.
    internal async Task ReleaseIfEmptyAsync(int remaining)
    {
        if (IsRunning)
        {
            if (remaining != 0)
            {
                return;
            }
            try
            {
                await CallAsync("app.quit");
            }
            catch (IOException) when (!IsRunning)
            {
                // The process can exit before acknowledging quit.
            }
            await process.WaitForExitAsync();
        }
        await process.ReleaseAsync(stopProcess: false);
    }
}
