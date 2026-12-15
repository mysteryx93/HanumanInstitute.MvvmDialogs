using System.Text.Json;

namespace MvvmDialogs.Samples.PhotoCraft.Tests;

public class FakePhotoCraftProcess : IPhotoCraftProcess
{
    private string _marker = string.Empty;
    private bool _replacement;

    public bool IsRunning => true;

    public string Files => throw new NotSupportedException();

    public void ReplaceCanvas() => _replacement = true;

    public Task StartAsync() => Task.CompletedTask;

    public Task WaitForExitAsync() => throw new NotSupportedException();

    public Task ReleaseAsync(bool stopProcess) => throw new NotSupportedException();

    public Task<JsonElement> CallAsync(string method, object? parameters)
    {
        if (method != "engine.execute")
        {
            throw new InvalidOperationException(method);
        }
        var request = JsonSerializer.SerializeToElement(parameters);
        var result = request.GetProperty("command").GetString() switch
        {
            "actions.insert" => RememberCreationMarker(request.GetProperty("params")),
            "actions.record" or "actions.stop" or "actions.play" or "actions.delete" => JsonSerializer.SerializeToElement(
                new
                {
                }),
            "session.inspect" => JsonSerializer.SerializeToElement(
                new
                {
                    documents = new[]
                    {
                        new
                        {
                            index = 0
                        }
                    }
                }),
            "document.inspect" => JsonSerializer.SerializeToElement(
                new
                {
                    width = _replacement ? 96 : 960,
                    height = _replacement ? 72 : 720,
                    layers = new[]
                    {
                        new
                        {
                            id = _replacement ? 23 : 11
                        }
                    },
                    snapshots = _replacement
                        ? new[]
                        {
                            new
                            {
                                id = 0,
                                name = "PhotoCraft 1"
                            }
                        }
                        : new[]
                        {
                            new
                            {
                                id = 0,
                                name = "PhotoCraft 1"
                            },
                            new
                            {
                                id = 1,
                                name = _marker
                            }
                        },
                    canUndo = false,
                    canRedo = false
                }),
            _ => throw new InvalidOperationException(request.ToString())
        };
        return Task.FromResult(result);
    }

    // Reflect the marker created by the launcher in the original canvas only.
    private JsonElement RememberCreationMarker(JsonElement parameters)
    {
        if (parameters.GetProperty("id").GetString() == "history.newSnapshot")
        {
            _marker = parameters.GetProperty("params").GetProperty("name").GetString()!;
        }
        return JsonSerializer.SerializeToElement(
            new
            {
            });
    }
}
