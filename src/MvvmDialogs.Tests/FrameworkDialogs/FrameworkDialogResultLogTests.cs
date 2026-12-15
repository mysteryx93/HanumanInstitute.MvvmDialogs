using HanumanInstitute.MvvmDialogs.FileSystem;

namespace HanumanInstitute.MvvmDialogs.Tests.FrameworkDialogs;

/// <summary>
/// Checks how framework dialog results are described in the log.
/// </summary>
public class FrameworkDialogResultLogTests
{
    [Fact]
    public void FormatDialogResult_StorageItems_ListsTheirNames()
    {
        IReadOnlyList<IDialogStorageFile> files =
        [
            Mock.Of<IDialogStorageFile>(x => x.Name == "first.txt"),
            Mock.Of<IDialogStorageFile>(x => x.Name == "second.txt")
        ];

        var text = FakeDialogManager.FormatResult(files);

        Assert.Equal("[first.txt, second.txt]", text);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(true, "True")]
    [InlineData("answer", "answer")]
    public void FormatDialogResult_OtherResults_UsesTheirText(object? result, string? expected)
    {
        var text = FakeDialogManager.FormatResult(result);

        Assert.Equal(expected, text);
    }
}
