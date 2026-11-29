using System.IO;
using System.Linq;
using System.Text.Json;
using HanumanInstitute.MvvmDialogs.FileSystem;

namespace MvvmDialogs.Samples.PhotoCraft;

// Routes operations to the canvas carrying this tab's session marker.
// The editor shared by the workspace's PhotoCraft tabs.
// The initial title shown in PhotoCraft.
internal class PhotoCraftDocument(PhotoCraftSession session, string title)
{
    private readonly string _marker = $"MvvmDialogs canvas {Guid.NewGuid():N}";
    private int _generation;
    private int _index = -1;
    private bool _connected;

    // Signals that the session no longer has an identifiable canvas for this tab.
    internal event EventHandler? Disconnected;

    // Reports a transient error while monitoring the external canvas.
    internal event EventHandler<string>? MonitoringError;

    internal PhotoCraftSession Session { get; } = session;

    // Creates a canvas and stamps it in one engine action before any follow-up requests.
    public async Task OpenAsync() => await Session.WithAccessAsync(async () =>
    {
        await Session.EnsureStartedAsync();
        _generation = Session.Generation;
        try
        {
            await Session.PlayActionAsync(
                "New canvas",
                singleUndo: false,
                target: null,
                ("file.new", new
                {
                    width = 960,
                    height = 720,
                    background = "white",
                    name = title
                }),
                ("history.newSnapshot", new
                {
                    name = _marker
                }));
        }
        catch (Exception) when (Session.IsRunning)
        {
            // A post-playback failure, such as deleting the action, can leave the stamped canvas open.
            var membership = await Session.ReadMembershipAsync();
            if (await membership.FindAsync(_marker, _index) is not { } created)
            {
                throw;
            }
            _index = created.Index;
        }
        _connected = true;
        Session.Track(this);
        return true;
    });

    // Fits the canvas to the PhotoCraft window.
    public Task FitAsync() => EditAsync(editor => editor.CallAsync(
        "ui.menu.invoke",
        new
        {
            id = "view.fitOnScreen"
        }));

    // Reads the canvas dimensions and available history actions.
    public Task<(int Width, int Height, bool CanUndo, bool CanRedo)> ReadStateAsync() => Session.WithAccessAsync(async () =>
    {
        var state = await FindConnectedAsync() ?? throw CanvasUnavailable();
        return (state.GetProperty("width").GetInt32(), state.GetProperty("height").GetInt32(),
            state.GetProperty("canUndo").GetBoolean(), state.GetProperty("canRedo").GetBoolean());
    });

    // Selects and verifies this canvas before running an editor operation.
    // The commands to run on the verified active canvas.
    public async Task EditAsync(Func<PhotoCraftSession, Task> operation) => await Session.WithAccessAsync(async () =>
    {
        if (!await TrySelectAsync())
        {
            throw CanvasUnavailable();
        }
        await operation(Session);
        return true;
    });

    // Asks PhotoCraft to bring the canvas forward.
    public Task FocusAsync() => EditAsync(editor => editor.CallAsync("ui.focus"));

    // Exports a copy of this canvas to the file authorized by the save picker.
    // The destination chosen by the user.
    public Task ExportPngAsync(IDialogStorageFile destination) => EditAsync(async editor =>
    {
        var name = $"{Guid.NewGuid():N}.png";
        var path = Path.Combine(editor.Files, name);
        try
        {
            await editor.CallAsync(
                "app.save",
                new
                {
                    path = name
                });
            await using var input = File.OpenRead(path);
            await using var output = await destination.OpenWriteAsync();
            await input.CopyToAsync(output);
        }
        finally
        {
            File.Delete(path);
        }
    });

    // Closes the verified canvas and waits for its unsaved-changes decision.
    public Task<bool> TryCloseAsync() => Session.WithAccessAsync(async () =>
    {
        if (!await TrySelectAsync())
        {
            return true;
        }

        await Session.CallAsync(
            "ui.menu.invoke",
            new
            {
                id = "file.close"
            });
        while (Session.IsRunning)
        {
            var state = await Session.CallAsync("ui.inspect");
            if (state.GetProperty("dialogs").EnumerateArray().Any(dialog => dialog.GetProperty("id").GetString() == "discard"))
            {
                await Task.Delay(250);
                continue;
            }
            var membership = state.TryGetProperty("session", out var session)
                ? new PhotoCraftMembership(Session, session.GetProperty("documents"))
                : await Session.ReadMembershipAsync();
            if (await FindAsync(membership) != null)
            {
                return false;
            }
            Disconnect();
            await Session.ReleaseIfEmptyAsync(membership.Count);
            return true;
        }
        Disconnect();
        await Session.ReleaseIfEmptyAsync(0);
        return true;
    });

    // Resolves this tab within the process generation that created it.
    // The inspected canvas, if the marker can still be verified.
    internal async Task<JsonElement?> FindAsync(PhotoCraftMembership membership)
    {
        if (!_connected || _generation != Session.Generation || !Session.IsRunning ||
            await membership.FindAsync(_marker, _index) is not { } found)
        {
            return null;
        }
        _index = found.Index;
        return found.State;
    }

    // Retires the tab once its canvas cannot be verified.
    internal void Disconnect()
    {
        if (_connected)
        {
            _connected = false;
            Session.Untrack(this);
            Disconnected?.Invoke(this, EventArgs.Empty);
        }
    }

    // Reports a polling failure without treating it as a confirmed close.
    internal void ReportMonitoringError(string message) => MonitoringError?.Invoke(this, message);

    // A recorded index is useful only after the marker has been rechecked.
    private async Task<JsonElement?> FindConnectedAsync()
    {
        if (!_connected)
        {
            return null;
        }
        var membership = await Session.ReadMembershipAsync();
        var state = await FindAsync(membership);
        if (!state.HasValue)
        {
            Disconnect();
            await Session.ReleaseIfEmptyAsync(membership.Count);
        }
        return state;
    }

    // Check the actual active canvas after asking the editor to select its index.
    private async Task<bool> TrySelectAsync()
    {
        if (!(await FindConnectedAsync()).HasValue)
        {
            return false;
        }
        await Session.ExecuteAsync(
            "document.activate",
            new
            {
                document = _index
            });
        await VerifyActiveAsync();
        return true;
    }

    // Rejects a prepared operation if another canvas became active.
    // The active canvas does not carry this tab's marker.
    internal async Task VerifyActiveAsync()
    {
        var active = await Session.ExecuteAsync("document.inspect");
        if (!PhotoCraftMembership.HasMarker(active, _marker))
        {
            throw CanvasUnavailable();
        }
    }

    // Tell the caller why its operation could not be routed.
    private static IOException CanvasUnavailable() => new("The launcher could not verify this canvas in PhotoCraft.");
}
