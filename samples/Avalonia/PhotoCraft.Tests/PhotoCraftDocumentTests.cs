using System.IO;
using System.Text.Json;

namespace MvvmDialogs.Samples.PhotoCraft.Tests;

/// <summary>
/// Verifies routing through the launcher when PhotoCraft reuses a tab index.
/// </summary>
public class PhotoCraftDocumentTests
{
    /// <summary>
    /// An open canvas with the same title and a different size cannot take over the retired tab.
    /// </summary>
    [Fact]
    public async Task ReadStateAsync_SameTitleAtFormerIndex_DisconnectsOriginalTab()
    {
        var process = new PhotoCraftProcessStub();
        var disconnected = false;
        var document = new PhotoCraftDocument(new PhotoCraftSession(process), "PhotoCraft 1");
        document.Disconnected += (_, _) => disconnected = true;
        await document.OpenAsync();
        var originalSize = await document.ReadStateAsync();
        process.ReplaceCanvas();

        var read = () => document.ReadStateAsync();

        await Assert.ThrowsAsync<IOException>(read);
        Assert.Equal(960, originalSize.Width);
        Assert.Equal(720, originalSize.Height);
        Assert.True(disconnected);
    }

    private class PhotoCraftProcessStub : IPhotoCraftProcess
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
}
