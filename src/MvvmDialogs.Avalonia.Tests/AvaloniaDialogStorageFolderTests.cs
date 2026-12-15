using System.IO;
using Avalonia.Platform.Storage;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class AvaloniaDialogStorageFolderTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LocalPath_FileUri_ReturnsFullPath(bool useRoot)
    {
        var root = OperatingSystem.IsWindows() ? @"C:\" : "/";
        var path = useRoot ? root : Path.Combine(root, "Test files");
        var item = new Mock<IStorageFolder>();
        item.SetupGet(x => x.Path).Returns(new Uri(path));
        using var storage = new AvaloniaDialogStorageFolder(item.Object);

        var localPath = storage.LocalPath;

        Assert.Equal(path, localPath);
    }

    [Theory]
    [InlineData("picked", UriKind.Relative)]
    [InlineData("content://provider/picked", UriKind.Absolute)]
    public void LocalPath_WithoutLocalFile_ReturnsNull(string path, UriKind kind)
    {
        var item = new Mock<IStorageFolder>();
        item.SetupGet(x => x.Path).Returns(new Uri(path, kind));
        using var storage = new AvaloniaDialogStorageFolder(item.Object);

        var localPath = storage.LocalPath;

        Assert.Null(localPath);
    }
}
