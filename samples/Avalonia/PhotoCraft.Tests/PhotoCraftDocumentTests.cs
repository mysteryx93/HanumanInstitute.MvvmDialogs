using System.IO;

namespace MvvmDialogs.Samples.PhotoCraft.Tests;

/// <summary>
/// Verifies routing through the launcher when PhotoCraft reuses a tab index.
/// </summary>
public class PhotoCraftDocumentTests
{
    [Fact]
    public async Task ReadStateAsync_SameTitleAtFormerIndex_DisconnectsOriginalTab()
    {
        var process = new FakePhotoCraftProcess();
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
}
