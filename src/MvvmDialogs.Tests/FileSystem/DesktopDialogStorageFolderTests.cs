using System.IO;
using HanumanInstitute.MvvmDialogs.FileSystem;

namespace HanumanInstitute.MvvmDialogs.Tests.FileSystem;

[Trait("Category", "Integration")]
public class DesktopDialogStorageFolderTests : IDisposable
{
    private DirectoryInfo Root { get; } = Directory.CreateTempSubdirectory();

    [Theory(Explicit = true)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CreateFileAsync_PathOutsideSelectedFolder_LeavesSiblingIntact(bool absolute)
    {
        using var folder = new DesktopDialogStorageFolder(Root.CreateSubdirectory("chosen"));
        var sibling = Path.Combine(Root.FullName, "existing.txt");
        File.WriteAllText(sibling, "original");
        var name = absolute ? sibling : Path.Combine("..", "existing.txt");

        var failure = await Record.ExceptionAsync(() => folder.CreateFileAsync(name));

        Assert.Equal("original", File.ReadAllText(sibling));
        Assert.IsType<ArgumentException>(failure);
    }

    [Theory(Explicit = true)]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("../sibling")]
    [InlineData("one/two")]
    public async Task ChildOperations_InvalidName_RejectsBeforeAccess(string name)
    {
        using var folder = new DesktopDialogStorageFolder(Root.CreateSubdirectory("chosen"));

        await Assert.ThrowsAsync<ArgumentException>("name", () => folder.GetFileAsync(name));
        await Assert.ThrowsAsync<ArgumentException>("name", () => folder.GetFolderAsync(name));
        await Assert.ThrowsAsync<ArgumentException>("name", () => folder.CreateFileAsync(name));
        await Assert.ThrowsAsync<ArgumentException>("name", () => folder.CreateFolderAsync(name));
        Assert.Empty(folder.Info.EnumerateFileSystemInfos());
    }

    [Fact(Explicit = true)]
    public async Task CreateFileAsync_ExistingChild_TruncatesOnlyOnCreation()
    {
        using var folder = new DesktopDialogStorageFolder(Root);
        using var child = await folder.CreateFolderAsync("drafts");
        Assert.NotNull(child);
        var path = Path.Combine(Root.FullName, "drafts", "notes #1.txt");
        File.WriteAllBytes(path, [1, 2, 3]);

        using var existing = await child.GetFileAsync("notes #1.txt");
        Assert.NotNull(existing);
        Assert.Equal(3UL, (await existing.GetBasicPropertiesAsync()).Size);
        Assert.Null(await child.GetFolderAsync("notes #1.txt"));

        using var created = await child.CreateFileAsync("notes #1.txt");

        Assert.Equal(path, created?.LocalPath);
        Assert.Equal(0UL, (await existing.GetBasicPropertiesAsync()).Size);
        await using var output = await existing.OpenWriteAsync();
        output.WriteByte(42);
    }

    public void Dispose() => Root.Delete(recursive: true);
}
