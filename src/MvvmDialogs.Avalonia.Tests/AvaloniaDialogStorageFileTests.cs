using System.IO;
using Avalonia.Platform.Storage;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Exercises replacement writes through the public Avalonia storage adapter.
/// </summary>
public class AvaloniaDialogStorageFileTests
{
    /// <summary>
    /// Replaces existing contents with a shorter payload.
    /// </summary>
    [Fact]
    public async Task OpenWriteAsync_ExistingContents_ReplacesAllBytes()
    {
        using var storage = new MemoryStream();
        storage.Write("abcdef"u8);
        var providerFile = new Mock<IStorageFile>();
        providerFile.Setup(item => item.OpenWriteAsync()).ReturnsAsync(storage);
        using var file = new AvaloniaDialogStorageFile(providerFile.Object);

        await using (var output = await file.OpenWriteAsync())
        {
            output.Write("xy"u8);
        }

        Assert.Equal("xy"u8.ToArray(), storage.ToArray());
    }

    /// <summary>
    /// Preserves a provider-managed stream that supports sequential writes only.
    /// </summary>
    [Fact]
    public async Task OpenWriteAsync_NonSeekableStream_ReturnsProviderStream()
    {
        var output = new Mock<Stream>(MockBehavior.Strict);
        output.SetupGet(stream => stream.CanSeek).Returns(false);
        var providerFile = new Mock<IStorageFile>();
        providerFile.Setup(item => item.OpenWriteAsync()).ReturnsAsync(output.Object);
        using var file = new AvaloniaDialogStorageFile(providerFile.Object);

        var stream = await file.OpenWriteAsync();

        Assert.Same(output.Object, stream);
    }
}
