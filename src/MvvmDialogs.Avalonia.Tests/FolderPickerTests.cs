using HanumanInstitute.MvvmDialogs.FileSystem;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Checks folder picker options and ownership of returned folders.
/// </summary>
public class FolderPickerTests
{
    /// <summary>
    /// Checks the picker mode forwarded by each folder API.
    /// </summary>
    [Theory]
    [InlineData(false, null, false)]
    [InlineData(true, null, null)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public async Task OpenFolder_WithSettings_ForwardsPickerMode(bool plural, bool? allowMultiple, bool? expected)
    {
        var manager = new Mock<IDialogManager>();
        manager.Setup(x => x.ShowFrameworkDialogAsync(null, It.IsAny<OpenFolderDialogSettings>(), null))
            .ReturnsAsync(Array.Empty<IDialogStorageFolder>());
        var dialogs = new DialogService(manager.Object);
        var settings = new OpenFolderDialogSettings
        {
            Title = "Choose a folder",
            AllowMultiple = allowMultiple
        };

        await (plural ? (Task)dialogs.ShowOpenFoldersDialogAsync(null, settings) : dialogs.ShowOpenFolderDialogAsync(null, settings));

        manager.Verify(
            x => x.ShowFrameworkDialogAsync(
                null,
                It.Is<OpenFolderDialogSettings>(s => s.AllowMultiple == expected && s.Title == "Choose a folder"),
                null),
            Times.Once);
    }

    [Fact]
    public async Task ShowOpenFolderDialogAsync_MultipleResults_DisposesExtraFolders()
    {
        var first = new Mock<IDialogStorageFolder>();
        var extra = new Mock<IDialogStorageFolder>();
        var manager = new Mock<IDialogManager>();
        manager.Setup(x => x.ShowFrameworkDialogAsync(null, It.IsAny<OpenFolderDialogSettings>(), null))
            .ReturnsAsync(
                new[]
                {
                    first.Object, extra.Object
                });
        var dialogs = new DialogService(manager.Object);

        using var selected = await dialogs.ShowOpenFolderDialogAsync(null);

        Assert.Same(first.Object, selected);
        first.Verify(folder => folder.Dispose(), Times.Never);
        extra.Verify(folder => folder.Dispose(), Times.Once);
    }
}
