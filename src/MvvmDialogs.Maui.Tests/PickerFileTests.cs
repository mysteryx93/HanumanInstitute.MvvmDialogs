using System.IO;
using HanumanInstitute.MvvmDialogs.Maui.Api;
using Microsoft.Maui.Storage;

namespace HanumanInstitute.MvvmDialogs.Maui.Tests;

public class PickerFileTests
{
    [Fact]
    public void LocalPath_ContentUri_RetainsProviderAddressWithoutClaimingLocalAccess()
    {
        const string address = "content://documents/42";
        using var file = new PickerFile(new FileResult(address) { FileName = "notes.txt" });

        Assert.Equal("notes.txt", file.Name);
        Assert.Equal(new Uri(address), file.Path);
        Assert.Null(file.LocalPath);
    }

    [Fact]
    public void LocalPath_FullyQualifiedPath_ProvidesFileUriAndOriginalPath()
    {
        var path = Path.GetFullPath("notes with spaces.txt");
        using var file = new PickerFile(new FileResult(path));

        Assert.Equal(path, file.LocalPath);
        Assert.True(file.Path.IsFile);
        Assert.Equal(path, file.Path.LocalPath);
    }

    [Fact]
    public async Task GetBasicPropertiesAsync_ContentUri_DoesNotAssumeLocalStorageAccess()
    {
        using var file = new PickerFile(new FileResult("content://documents/42") { FileName = "draft.txt" });

        var properties = await file.GetBasicPropertiesAsync();

        Assert.Null(properties.Size);
        Assert.Null(properties.DateCreated);
        Assert.Null(properties.DateModified);
        Assert.Null(await file.GetParentAsync());
        using var destination = new FileSystem.DesktopDialogStorageFolder(Path.GetFullPath("."));
        Assert.Null(await file.MoveAsync(destination));
        await Assert.ThrowsAsync<NotSupportedException>(file.DeleteAsync);
    }

    [Fact]
    public void Path_RelativeProviderName_DoesNotResolveAgainstWorkingDirectory()
    {
        using var file = new PickerFile(new FileResult("inbox/draft.txt") { FileName = "draft.txt" });

        Assert.False(file.Path.IsAbsoluteUri);
        Assert.Equal("draft.txt", file.Path.OriginalString);
        Assert.Null(file.LocalPath);
    }

    [Fact]
    public async Task OpenWriteAsync_ReadOnlySelection_RejectsWrite()
    {
        using var file = new PickerFile(new FileResult("notes.txt"));

        Func<Task> write = () => file.OpenWriteAsync();

        await Assert.ThrowsAsync<NotSupportedException>(write);
    }
}
