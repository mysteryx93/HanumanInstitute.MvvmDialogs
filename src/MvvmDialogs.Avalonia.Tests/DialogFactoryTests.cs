using Avalonia.Controls.Platform;
using Avalonia.Platform.Storage;
using HanumanInstitute.MvvmDialogs.FileSystem;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Exercises the public dialog factory with the storage provider registered by the host.
/// </summary>
public class DialogFactoryTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public Task ShowDialogAsync_OpenFolderSettings_ForwardsPickerOptions(bool? allowMultiple, bool expected) =>
        RunPickerAsync(async (owner, provider) =>
        {
            const string title = "Choose a folder";
            var factory = new DialogFactory();
            var settings = new OpenFolderDialogSettings
            {
                Title = title,
                AllowMultiple = allowMultiple
            };
            provider.Setup(storage => storage.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()))
                .ReturnsAsync(Array.Empty<IStorageFolder>());

            await factory.ShowDialogAsync(owner, settings);

            provider.Verify(
                storage => storage.OpenFolderPickerAsync(
                    It.Is<FolderPickerOpenOptions>(options => options.Title == title && options.AllowMultiple == expected)),
                Times.Once);
        });

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public Task ShowDialogAsync_SuggestedFolder_DisposesOnlyAcquiredFolder(bool borrowed, bool pickerFails) =>
        RunPickerAsync(async (owner, provider) =>
        {
            var folder = new Mock<IStorageFolder>();
            provider.Setup(storage => storage.TryGetFolderFromPathAsync(It.IsAny<Uri>())).ReturnsAsync(folder.Object);
            using IDialogStorageFolder start = borrowed
                ? folder.Object.ToDialog()
                : new DesktopDialogStorageFolder(Environment.CurrentDirectory);
            var settings = new OpenFolderDialogSettings
            {
                SuggestedStartLocation = start
            };
            var failure = new InvalidOperationException("Picker failed.");
            var factory = new DialogFactory();
            provider.Setup(storage => storage.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()))
                .Returns((FolderPickerOpenOptions options) =>
                {
                    Assert.Same(folder.Object, options.SuggestedStartLocation);
                    folder.Verify(item => item.Dispose(), Times.Never);
                    return pickerFails
                        ? Task.FromException<IReadOnlyList<IStorageFolder>>(failure)
                        : Task.FromResult<IReadOnlyList<IStorageFolder>>([]);
                });

            var result = await Record.ExceptionAsync(() => factory.ShowDialogAsync(owner, settings));

            Assert.Same(pickerFails ? failure : null, result);
            provider.Verify(storage => storage.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()), Times.Once);
            folder.Verify(item => item.Dispose(), borrowed ? Times.Never() : Times.Once());
        });

    [Fact]
    public Task ShowDialogAsync_OpenFileSelection_PreservesPickerOptionsAndResult() =>
        RunPickerAsync(async (owner, provider) =>
        {
            const string name = "example.pickerprobe";
            var calls = new List<FilePickerOpenOptions>();
            var source = Mock.Of<IStorageFile>();
            var report = new FileFilter("Report", "pickerprobe");
            var settings = new OpenFileDialogSettings
            {
                SuggestedFileName = name,
                Filters = [new("Text", ".TXT"), report, new("All files", "*")]
            };
            provider.Setup(storage => storage.OpenFilePickerWithResultAsync(It.IsAny<FilePickerOpenOptions>()))
                .Callback<FilePickerOpenOptions>(calls.Add)
                .ReturnsAsync((FilePickerOpenOptions options) =>
                {
                    settings.Filters.RemoveAt(0);
                    return new OpenFilePickerResult
                    {
                        Files = [source],
                        SelectedFileType = options.FileTypeFilter[1]
                    };
                });
            var factory = new DialogFactory();
            factory.RegisterFileTypes(
                new(".PickerProbe", "application/vnd.example.picker-probe", "com.example.picker-probe"),
                new("txt", mimeType: "application/vnd.example.text"));

            var result = await factory.ShowDialogAsync(owner, settings);

            var options = Assert.Single(calls);
            var filters = options.FileTypeFilter;
            Assert.Equal(name, options.SuggestedFileName);
            Assert.Equal(
                new[]
                {
                    "application/vnd.example.text"
                },
                filters[0].MimeTypes);
            Assert.Equal(
                new[]
                {
                    "public.plain-text"
                },
                filters[0].AppleUniformTypeIdentifiers);
            Assert.Equal(
                new[]
                {
                    "application/vnd.example.picker-probe"
                },
                filters[1].MimeTypes);
            Assert.Equal(
                new[]
                {
                    "com.example.picker-probe"
                },
                filters[1].AppleUniformTypeIdentifiers);
            Assert.Same(FilePickerFileTypes.All, filters[2]);
            using var selected = Assert.IsType<AvaloniaDialogStorageFile>(
                Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<IDialogStorageFile>>(result)));
            Assert.Same(source, selected.Source);
            Assert.Same(report, settings.SelectedFileType);
        });

    [Fact]
    public Task ShowDialogAsync_DuplicateAllFilesFilters_LeavesSelectedTypeUnknown() =>
        RunPickerAsync(async (owner, provider) =>
        {
            var all = new FileFilter("All files", "*");
            var other = new FileFilter("Everything", "*");
            var settings = new OpenFileDialogSettings
            {
                Filters = [all, other],
                SuggestedFileType = other
            };
            var factory = new DialogFactory();
            provider.Setup(storage => storage.OpenFilePickerWithResultAsync(It.IsAny<FilePickerOpenOptions>()))
                .ReturnsAsync(
                    new OpenFilePickerResult
                    {
                        Files = [Mock.Of<IStorageFile>()],
                        SelectedFileType = FilePickerFileTypes.All
                    });

            var result = await factory.ShowDialogAsync(owner, settings);

            using var selected = Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<IDialogStorageFile>>(result));
            Assert.Null(settings.SelectedFileType);
        });

    [Fact]
    public async Task ShowDialogAsync_CoveredOwnerConfirmingClose_UsesForegroundProvider()
    {
        await using var ui = new HeadlessSession(typeof(PickerAppBuilder));
        await ui.Run(async () =>
        {
            var window = new Window();
            var factory = new DialogFactory();
            var settings = new OpenFolderDialogSettings();
            Task<object> picker = null;
            var navigation = new NavigationManager(owner =>
            {
                picker = factory.ShowDialogAsync(owner, settings);
                return Task.FromResult(false);
            });
            var editor = new FirstViewModel();
            var foreground = new SecondViewModel();
            var definition = new ViewDefinition(typeof(UserControl), static () => new UserControl());
            navigation.Launch(window);
            navigation.Show(editor, definition);
            navigation.Show(foreground, definition);
            window.Content = navigation.CurrentView;
            ui.ShowWindow(window);
            var provider = Mock.Get(window.StorageProvider);
            provider.Setup(storage => storage.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()))
                .ReturnsAsync(Array.Empty<IStorageFolder>());

            navigation.Close(editor);

            Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<IDialogStorageFolder>>(await picker));
            provider.Verify(storage => storage.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()), Times.Once);
        });
    }

    [Fact]
    public Task ShowDialogAsync_SaveFiltersChanged_ReportsDisplayedFilter() =>
        RunPickerAsync(async (owner, provider) =>
        {
            var factory = new DialogFactory();
            var text = new FileFilter("Text", "txt");
            var settings = new SaveFileDialogSettings
            {
                Filters = [text, new("Image", "png")]
            };
            var file = Mock.Of<IStorageFile>();
            provider.Setup(storage => storage.SaveFilePickerWithResultAsync(It.IsAny<FilePickerSaveOptions>()))
                .ReturnsAsync((FilePickerSaveOptions options) =>
                {
                    settings.Filters.RemoveAt(0);
                    return new SaveFilePickerResult
                    {
                        File = file,
                        SelectedFileType = options.FileTypeChoices[0]
                    };
                });

            var result = await factory.ShowDialogAsync(owner, settings);

            using var selected = Assert.IsType<AvaloniaDialogStorageFile>(result);
            Assert.Same(file, selected.Source);
            Assert.Same(text, settings.SelectedFileType);
        });

    [Fact]
    public Task ShowDialogAsync_SeparateFactories_KeepIndependentFileTypes() =>
        RunPickerAsync(async (owner, provider) =>
        {
            var mimeTypes = new List<string>();
            provider.Setup(storage => storage.OpenFilePickerWithResultAsync(It.IsAny<FilePickerOpenOptions>()))
                .Callback<FilePickerOpenOptions>(options =>
                    mimeTypes.Add(Assert.Single(Assert.Single(options.FileTypeFilter).MimeTypes)))
                .ReturnsAsync(
                    new OpenFilePickerResult
                    {
                        Files = []
                    });
            var customFactory = new DialogFactory();
            var defaultFactory = new DialogFactory();
            customFactory.RegisterFileTypes(new FileTypeRegistration("txt", mimeType: "application/vnd.example.text"));
            var settings = new OpenFileDialogSettings
            {
                Filters = [new("Text", "txt")]
            };

            await customFactory.ShowDialogAsync(owner, settings);
            await defaultFactory.ShowDialogAsync(owner, settings);

            Assert.Equal(
                new[]
                {
                    "application/vnd.example.text", "text/plain"
                },
                mimeTypes);
        });

    // Gives each picker test its own provider through Avalonia's host configuration.
    private static async Task RunPickerAsync(Func<IView, Mock<IStorageProvider>, Task> test)
    {
        await using var ui = new HeadlessSession(typeof(PickerAppBuilder));
        await ui.Run(() =>
        {
            var window = new Window();
            return test(window.AsWrapper(), Mock.Get(window.StorageProvider));
        });
    }

    public static class PickerAppBuilder
    {
        /// <summary>
        /// Registers a storage provider for headless picker calls.
        /// </summary>
        public static AppBuilder BuildAvaloniaApp()
        {
            var factory = new Mock<IStorageProviderFactory>();
            factory.Setup(storage => storage.CreateProvider(It.IsAny<TopLevel>())).Returns(() => Mock.Of<IStorageProvider>());
            return HeadlessAppBuilder.BuildAvaloniaApp().With(factory.Object);
        }
    }
}
