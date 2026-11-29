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
        var directory = Environment.CurrentDirectory;
        var path = useRoot ? Path.GetPathRoot(directory)! : directory;
        var item = new Mock<IStorageFolder>();
        item.SetupGet(folder => folder.Path).Returns(new Uri(path));
        var storage = new AvaloniaDialogStorageFolder(item.Object);
        var expected = new DirectoryInfo(path).FullName;

        var localPath = storage.LocalPath;

        Assert.Equal(expected, localPath);
    }

    [Theory]
    [InlineData("picked", UriKind.Relative)]
    [InlineData("content://provider/picked", UriKind.Absolute)]
    public void LocalPath_WithoutLocalFile_ReturnsNull(string path, UriKind kind)
    {
        var item = new Mock<IStorageFolder>();
        item.SetupGet(folder => folder.Path).Returns(new Uri(path, kind));
        var storage = new AvaloniaDialogStorageFolder(item.Object);

        var localPath = storage.LocalPath;

        Assert.Null(localPath);
    }
}
