using HanumanInstitute.MvvmDialogs.FileSystem;

namespace HanumanInstitute.MvvmDialogs.Tests.FrameworkDialogs;

public class PickerTests
{
    private readonly Mock<IDialogManager> _manager = new();
    private readonly FakeDialogService _service;

    public PickerTests() => _service = new FakeDialogService(_manager.Object);

    [Theory]
    [InlineData(null, false)]
    [InlineData(true, true)]
    public async Task ShowOpenFolderDialogAsync_ImplicitOrExplicitMode_ForwardsSettings(bool? multiple, bool expected)
    {
        var settings = new OpenFolderDialogSettings { AllowMultiple = multiple, Title = "Projects" };

        using var selection = await _service.ShowOpenFolderDialogAsync(null, settings);

        _manager.Verify(x => x.ShowFrameworkDialogAsync(null,
            It.Is<OpenFolderDialogSettings>(s => s.AllowMultiple == expected && s.Title == "Projects")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShowOpenFoldersDialogAsync_ExplicitOrDefaultMode_LeavesChoiceToProvider(bool? multiple)
    {
        var settings = new OpenFolderDialogSettings { AllowMultiple = multiple, Title = "Projects" };

        await _service.ShowOpenFoldersDialogAsync(null, settings);

        _manager.Verify(x => x.ShowFrameworkDialogAsync(null,
            It.Is<OpenFolderDialogSettings>(s => s.AllowMultiple == multiple && s.Title == "Projects")));
    }

    [Fact]
    public async Task ShowOpenFolderDialogAsync_MultipleResults_DisposesOnlyExtras()
    {
        var first = new Mock<IDialogStorageFolder>();
        var extra = new Mock<IDialogStorageFolder>();
        _manager.Setup(x => x.ShowFrameworkDialogAsync(null, It.IsAny<OpenFolderDialogSettings>()))
            .ReturnsAsync(new[] { first.Object, extra.Object });

        using var selected = await _service.ShowOpenFolderDialogAsync(null);

        Assert.Same(first.Object, selected);
        first.Verify(x => x.Dispose(), Times.Never);
        extra.Verify(x => x.Dispose(), Times.Once);
    }

    [Fact]
    public async Task ShowOpenFilesDialogAsync_DefaultSettings_RequestsAndReturnsAllSelections()
    {
        using var first = Mock.Of<IDialogStorageFile>();
        using var second = Mock.Of<IDialogStorageFile>();
        _manager.Setup(x => x.ShowFrameworkDialogAsync(null, It.Is<OpenFileDialogSettings>(s => s.AllowMultiple == true)))
            .ReturnsAsync(new[] { first, second });

        var files = await _service.ShowOpenFilesDialogAsync(null);

        Assert.Equal([first, second], files);
    }

    [Fact]
    public async Task ShowOpenFilesDialogAsync_CancelledAfterSelection_ClearsStaleType()
    {
        var settings = new OpenFileDialogSettings { SelectedFileType = new FileFilter("Image", "png") };
        _manager.Setup(x => x.ShowFrameworkDialogAsync(null, settings)).ReturnsAsync((object?)null);

        var files = await _service.ShowOpenFilesDialogAsync(null, settings);

        Assert.Empty(files);
        Assert.Null(settings.SelectedFileType);
    }

    [Fact]
    public async Task ShowSaveFileDialogAsync_CancelledAfterSelection_ClearsStaleType()
    {
        var settings = new SaveFileDialogSettings { SelectedFileType = new FileFilter("Image", "png") };
        _manager.Setup(x => x.ShowFrameworkDialogAsync(null, settings)).ReturnsAsync((object?)null);

        using var file = await _service.ShowSaveFileDialogAsync(null, settings);

        Assert.Null(file);
        Assert.Null(settings.SelectedFileType);
    }
}
