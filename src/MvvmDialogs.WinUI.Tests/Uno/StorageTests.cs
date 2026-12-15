using System.IO;
using System.Linq;
using Windows.Storage;

namespace HanumanInstitute.MvvmDialogs.WinUI.Tests;

[Trait("Category", "Integration")]
public class StorageTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory();

    [Fact(Explicit = true)]
    public async Task OpenWriteAsync_ShorterReplacement_TruncatesOriginalFile()
    {
        var path = Path.Combine(_directory.FullName, "notes.txt");
        File.WriteAllText(path, "long original");
        var source = await StorageFile.GetFileFromPathAsync(path);
        using var file = new UnoDialogStorageFile(source);

        await using (var output = await file.OpenWriteAsync())
        {
            output.Write("new"u8);
        }

        Assert.Same(source, file.Source);
        Assert.Equal(path, file.LocalPath);
        Assert.Equal("new", File.ReadAllText(path));
    }

    [Fact(Explicit = true)]
    public async Task GetItemsAsync_MixedFolder_ExposesTypedItemsAndRejectsWrongKind()
    {
        Directory.CreateDirectory(Path.Combine(_directory.FullName, "drafts"));
        File.WriteAllText(Path.Combine(_directory.FullName, "notes.txt"), "notes");
        using var folder = new UnoDialogStorageFolder(await StorageFolder.GetFolderFromPathAsync(_directory.FullName));

        var items = await folder.GetItemsAsync().ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal("notes.txt", Assert.Single(items.OfType<UnoDialogStorageFile>()).Source.Name);
        Assert.Equal("drafts", Assert.Single(items.OfType<UnoDialogStorageFolder>()).Source.Name);
        Assert.Null(await folder.GetFileAsync("drafts"));
        Assert.Null(await folder.GetFolderAsync("notes.txt"));
    }

    [Fact(Explicit = true)]
    public async Task MoveAsync_CreatedFile_ReturnsReadableFileInDestination()
    {
        using var root = new UnoDialogStorageFolder(await StorageFolder.GetFolderFromPathAsync(_directory.FullName));
        using var folder = await root.CreateFolderAsync("archive");
        using var file = await root.CreateFileAsync("notes.txt");
        File.WriteAllText(Path.Combine(_directory.FullName, "notes.txt"), "contents");

        using var moved = await file!.MoveAsync(folder!);

        Assert.False(File.Exists(Path.Combine(_directory.FullName, "notes.txt")));
        var target = Assert.IsType<UnoDialogStorageFile>(moved);
        Assert.Equal(Path.Combine(_directory.FullName, "archive", "notes.txt"), target.LocalPath);
        await using var stream = await target.OpenReadAsync();
        using var reader = new StreamReader(stream);
        Assert.Equal("contents", await reader.ReadToEndAsync(TestContext.Current.CancellationToken));
    }

    [Fact(Explicit = true)]
    public async Task DeleteAsync_SelectedFile_ReportsMetadataAndRemovesOnlyFile()
    {
        var path = Path.Combine(_directory.FullName, "notes #1.txt");
        File.WriteAllBytes(path, [1, 2, 3]);
        using var file = new UnoDialogStorageFile(await StorageFile.GetFileFromPathAsync(path));
        using var parent = await file.GetParentAsync();

        var properties = await file.GetBasicPropertiesAsync();

        Assert.Equal(3UL, properties.Size);
        Assert.Equal(path, file.LocalPath);
        Assert.Equal(_directory.FullName, parent?.LocalPath);
        await file.DeleteAsync();
        Assert.True(Directory.Exists(_directory.FullName));
        Assert.Null(await parent!.GetFileAsync(file.Name));
    }

    [Fact(Explicit = true)]
    public async Task MoveAsync_UnsupportedDestination_PreservesOriginalContents()
    {
        var path = Path.Combine(_directory.FullName, "notes.txt");
        File.WriteAllText(path, "draft");
        using var file = new UnoDialogStorageFile(await StorageFile.GetFileFromPathAsync(path));
        using var destination = new FileSystem.DesktopDialogStorageFolder(_directory.FullName);

        using var moved = await file.MoveAsync(destination);

        Assert.Null(moved);
        Assert.Equal("draft", File.ReadAllText(path));
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
