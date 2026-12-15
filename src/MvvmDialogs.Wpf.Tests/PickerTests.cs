using HanumanInstitute.MvvmDialogs.FileSystem;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using HanumanInstitute.MvvmDialogs.Tests;
using Moq;

namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class PickerTests
{
    private FakeSyncDialogFactory Factory { get; } = new();
    private FakeOwnerLookupManager Manager { get; }
    private DialogService Model { get; }

    public PickerTests()
    {
        Manager = new(new FakeForwardingFactory(Factory));
        Model = new(Manager);
    }

    [Fact]
    public async Task ShowDialog_NativePicker_RejectsOwnerWithoutWindow()
    {
        var factory = new DialogFactory();
        var owner = new FakeView();
        var settings = new OpenFileDialogSettings();

        Assert.Throws<ArgumentException>("owner", () => factory.ShowDialog(owner, settings));
        await Assert.ThrowsAsync<ArgumentException>("owner", () => factory.ShowDialogAsync(owner, settings));
    }

    [Fact]
    public async Task ShowDialog_UnhandledSettings_ForwardsCustomOwnerThroughBothEntryPoints()
    {
        var handler = new FakeMessageBoxFactory();
        var factory = new DialogFactory(new FakeForwardingFactory(handler));
        var owner = new FakeView();
        var other = new FakeView();
        var settings = new object();

        Assert.Equal(true, factory.ShowDialog(owner, settings));
        Assert.Same(owner, handler.Owner);
        Assert.Equal(true, await factory.ShowDialogAsync(other, settings));
        Assert.Same(other, handler.Owner);
    }

    [Fact]
    public void ShowOpenFileDialog_DefaultSettings_RequestsOneFileFromOwner()
    {
        using var result = Model.ShowOpenFileDialog(Manager.OwnerModel);

        Assert.Null(result);
        Assert.Same(Manager.OwnerView, Factory.Owner);
        Assert.False(Assert.IsType<OpenFileDialogSettings>(Factory.Settings).AllowMultiple);
    }

    [Fact]
    public void ShowOpenFileDialog_MultipleSelected_TransfersOnlyFirstFileToCaller()
    {
        var first = new Mock<IDialogStorageFile>();
        var extra = new Mock<IDialogStorageFile>();
        Factory.Result = new[] { first.Object, extra.Object };
        var settings = new WpfOpenFileDialogSettings { AllowMultiple = true };

        using var result = Model.ShowOpenFileDialog(null, settings);

        Assert.Same(settings, Factory.Settings);
        Assert.True(settings.AllowMultiple);
        Assert.Same(first.Object, result);
        first.Verify(x => x.Dispose(), Times.Never);
        extra.Verify(x => x.Dispose(), Times.Once);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(false, false)]
    public void ShowOpenFilesDialog_Cancelled_ClearsPreviousFilterAndPreservesMultiplicity(bool? multiple, bool expected)
    {
        var settings = new OpenFileDialogSettings { AllowMultiple = multiple, SelectedFileType = new("Text", "txt") };

        var result = Model.ShowOpenFilesDialog(null, settings);

        Assert.Empty(result);
        Assert.Same(settings, Factory.Settings);
        Assert.Null(settings.SelectedFileType);
        Assert.Equal(expected, settings.AllowMultiple);
    }

    [Fact]
    public void ShowSaveFileDialog_Cancelled_ClearsPreviousSelectionOnOriginalSettings()
    {
        var filter = new FileFilter("Text", "txt");
        var settings = new WpfSaveFileDialogSettings { SelectedFileType = filter, SuggestedFileType = filter };

        using var result = Model.ShowSaveFileDialog(null, settings);

        Assert.Null(result);
        Assert.Same(settings, Factory.Settings);
        Assert.Null(settings.SelectedFileType);
        Assert.Same(filter, settings.SuggestedFileType);
    }

    [Fact]
    public void ShowOpenFolderDialog_DefaultSettings_RequestsOnlyOneFolder()
    {
        using var selection = Model.ShowOpenFolderDialog(Manager.OwnerModel);

        Assert.False(Assert.IsType<OpenFolderDialogSettings>(Factory.Settings).AllowMultiple);
    }

    [Fact]
    public void ShowOpenFolderDialog_MultipleSelected_TransfersOnlyFirstFolderToCaller()
    {
        var first = new Mock<IDialogStorageFolder>();
        var extra = new Mock<IDialogStorageFolder>();
        Factory.Result = new[] { first.Object, extra.Object };

        using var result = Model.ShowOpenFolderDialog(null, new() { AllowMultiple = true });

        Assert.True(Assert.IsType<OpenFolderDialogSettings>(Factory.Settings).AllowMultiple);
        Assert.Same(first.Object, result);
        first.Verify(x => x.Dispose(), Times.Never);
        extra.Verify(x => x.Dispose(), Times.Once);
    }

    [Fact]
    public void ShowOpenFoldersDialog_Cancelled_ReturnsEmptyList()
    {
        var result = Model.ShowOpenFoldersDialog(null);

        Assert.IsType<OpenFolderDialogSettings>(Factory.Settings);
        Assert.Empty(result);
    }
}
