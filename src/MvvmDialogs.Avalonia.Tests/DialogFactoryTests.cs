using Avalonia.Controls.Platform;
using Avalonia.Platform.Storage;
using HanumanInstitute.MvvmDialogs.FileSystem;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Exercises the public dialog factory with the storage provider registered by the host.
/// </summary>
[Trait("Category", "Integration")]
public class DialogFactoryTests
{
    private readonly DialogFactory _factory = new();

    [Theory(Explicit = true)]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public Task ShowDialogAsync_OpenFolderSettings_ForwardsPickerOptions(bool? allowMultiple, bool expected) =>
        RunPickerAsync(async (owner, provider) =>
        {
            const string title = "Choose a folder";
            var settings = new OpenFolderDialogSettings
            {
                Title = title,
                AllowMultiple = allowMultiple
            };
            provider.Setup(x => x.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()))
                .ReturnsAsync(Array.Empty<IStorageFolder>());

            await _factory.ShowDialogAsync(owner, settings);

            provider.Verify(
                storage => storage.OpenFolderPickerAsync(
                    It.Is<FolderPickerOpenOptions>(x => x.Title == title && x.AllowMultiple == expected)),
                Times.Once);
        });

    [Theory(Explicit = true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public Task ShowDialogAsync_SuggestedFolder_DisposesOnlyAcquiredFolder(bool borrowed, bool pickerFails) =>
        RunPickerAsync(async (owner, provider) =>
        {
            var folder = new Mock<IStorageFolder>();
            var path = new Uri("file:///picker/start");
            provider.Setup(x => x.TryGetFolderFromPathAsync(path)).ReturnsAsync(folder.Object);
            using IDialogStorageFolder start = borrowed
                ? folder.Object.ToDialog()
                : Mock.Of<IDialogStorageFolder>(x => x.Path == path);
            var settings = new OpenFolderDialogSettings
            {
                SuggestedStartLocation = start
            };
            var failure = new InvalidOperationException("Picker failed.");
            provider.Setup(x => x.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()))
                .Returns((FolderPickerOpenOptions options) =>
                {
                    Assert.Same(folder.Object, options.SuggestedStartLocation);
                    folder.Verify(x => x.Dispose(), Times.Never);
                    return pickerFails
                        ? Task.FromException<IReadOnlyList<IStorageFolder>>(failure)
                        : Task.FromResult<IReadOnlyList<IStorageFolder>>([]);
                });

            var result = await Record.ExceptionAsync(() => _factory.ShowDialogAsync(owner, settings));

            Assert.Same(pickerFails ? failure : null, result);
            provider.Verify(x => x.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()), Times.Once);
            folder.Verify(x => x.Dispose(), borrowed ? Times.Never() : Times.Once());
        });

    [Fact(Explicit = true)]
    public Task ShowDialogAsync_CustomFileTypes_MergesOverridesWithDefaults() =>
        RunPickerAsync(async (owner, provider) =>
        {
            var settings = new OpenFileDialogSettings
            {
                SuggestedFileName = "example.pickerprobe",
                Filters = [new("Text", ".TXT"), new("Report", "pickerprobe"), new("All files", "*")]
            };
            _factory.RegisterFileTypes(
                new(".PickerProbe", "application/vnd.example.picker-probe", "com.example.picker-probe"),
                new("txt", mimeType: "application/vnd.example.text"));
            var calls = CaptureOpenOptions(provider);

            await _factory.ShowDialogAsync(owner, settings);

            var options = Assert.Single(calls);
            Assert.Equal("example.pickerprobe", options.SuggestedFileName);
            var filters = options.FileTypeFilter;
            Assert.Equal("application/vnd.example.text", Assert.Single(filters[0].MimeTypes));
            Assert.Equal("public.plain-text", Assert.Single(filters[0].AppleUniformTypeIdentifiers));
            Assert.Equal("application/vnd.example.picker-probe", Assert.Single(filters[1].MimeTypes));
            Assert.Equal("com.example.picker-probe", Assert.Single(filters[1].AppleUniformTypeIdentifiers));
            Assert.Same(FilePickerFileTypes.All, filters[2]);
        });

    [Fact(Explicit = true)]
    public Task ShowDialogAsync_OpenFiltersChanged_ReportsDisplayedFilter() =>
        RunPickerAsync(async (owner, provider) =>
        {
            var source = Mock.Of<IStorageFile>();
            var report = new FileFilter("Report", "pdf");
            var settings = new OpenFileDialogSettings { Filters = [new("Text", "txt"), report] };
            provider.Setup(x => x.OpenFilePickerWithResultAsync(It.IsAny<FilePickerOpenOptions>()))
                .ReturnsAsync((FilePickerOpenOptions options) =>
                {
                    settings.Filters.RemoveAt(0);
                    return new OpenFilePickerResult { Files = [source], SelectedFileType = options.FileTypeFilter[1] };
                });

            var result = await _factory.ShowDialogAsync(owner, settings);

            using var selected = Assert.IsType<AvaloniaDialogStorageFile>(
                Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<IDialogStorageFile>>(result)));
            Assert.Same(source, selected.Source);
            Assert.Same(report, settings.SelectedFileType);
        });

    [Fact(Explicit = true)]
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
            provider.Setup(x => x.OpenFilePickerWithResultAsync(It.IsAny<FilePickerOpenOptions>()))
                .ReturnsAsync(
                    new OpenFilePickerResult
                    {
                        Files = [Mock.Of<IStorageFile>()],
                        SelectedFileType = FilePickerFileTypes.All
                    });

            var result = await _factory.ShowDialogAsync(owner, settings);

            using var selected = Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<IDialogStorageFile>>(result));
            Assert.Null(settings.SelectedFileType);
        });

    [Fact(Explicit = true)]
    public async Task ShowDialogAsync_CoveredOwnerConfirmingClose_UsesForegroundProvider()
    {
        await using var ui = new HeadlessSession(typeof(PickerAppBuilder));
        await ui.Run(async () =>
        {
            var window = new Window();
            var settings = new OpenFolderDialogSettings();
            var picker = new TaskCompletionSource<Task<object>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var navigation = new NavigationManager
            {
                DialogManager = new DialogManager()
            };
            ConfirmingViewModel editor = null, foreground = null;
            editor = new ConfirmingViewModel(() => ConfirmAsync(editor));
            foreground = new ConfirmingViewModel(() => ConfirmAsync(foreground));
            var definition = new ViewDefinition(typeof(UserControl), static () => new UserControl());
            navigation.AttachView(window);
            navigation.Show(editor, definition);
            navigation.Show(foreground, definition);
            window.Content = navigation.CurrentView;
            ui.ShowWindow(window);
            var provider = Mock.Get(window.StorageProvider);
            provider.Setup(x => x.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()))
                .ReturnsAsync(Array.Empty<IStorageFolder>());

            navigation.Close(editor);

            var shown = await picker.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<IDialogStorageFolder>>(await shown));
            provider.Verify(x => x.OpenFolderPickerAsync(It.IsAny<FolderPickerOpenOptions>()), Times.Once);

            // The covered editor's page declines after opening a picker over its own view.
            Task<bool> ConfirmAsync(ConfirmingViewModel model)
            {
                picker.TrySetResult(_factory.ShowDialogAsync(navigation.Stack.FindOpenView(model), settings));
                return Task.FromResult(false);
            }
        });
    }

    [Fact(Explicit = true)]
    public Task ShowDialogAsync_SaveFiltersChanged_ReportsDisplayedFilter() =>
        RunPickerAsync(async (owner, provider) =>
        {
            var text = new FileFilter("Text", "txt");
            var settings = new SaveFileDialogSettings
            {
                Filters = [text, new("Image", "png")]
            };
            var file = Mock.Of<IStorageFile>();
            provider.Setup(x => x.SaveFilePickerWithResultAsync(It.IsAny<FilePickerSaveOptions>()))
                .ReturnsAsync((FilePickerSaveOptions options) =>
                {
                    settings.Filters.RemoveAt(0);
                    return new SaveFilePickerResult
                    {
                        File = file,
                        SelectedFileType = options.FileTypeChoices[0]
                    };
                });

            var result = await _factory.ShowDialogAsync(owner, settings);

            using var selected = Assert.IsType<AvaloniaDialogStorageFile>(result);
            Assert.Same(file, selected.Source);
            Assert.Same(text, settings.SelectedFileType);
        });

    [Fact(Explicit = true)]
    public Task ShowDialogAsync_SeparateFactories_KeepIndependentFileTypes() =>
        RunPickerAsync(async (owner, provider) =>
        {
            var calls = CaptureOpenOptions(provider);
            _factory.RegisterFileTypes(new FileTypeRegistration("txt", mimeType: "application/vnd.example.text"));
            var settings = new OpenFileDialogSettings { Filters = [new("Text", "txt")] };

            await _factory.ShowDialogAsync(owner, settings);
            await new DialogFactory().ShowDialogAsync(owner, settings);

            Assert.Equal(["application/vnd.example.text", "text/plain"],
                calls.Select(x => Assert.Single(Assert.Single(x.FileTypeFilter).MimeTypes)));
        });

    private static List<FilePickerOpenOptions> CaptureOpenOptions(Mock<IStorageProvider> provider)
    {
        var calls = new List<FilePickerOpenOptions>();
        provider.Setup(x => x.OpenFilePickerWithResultAsync(It.IsAny<FilePickerOpenOptions>()))
            .Callback<FilePickerOpenOptions>(calls.Add)
            .ReturnsAsync(new OpenFilePickerResult { Files = [] });
        return calls;
    }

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
            factory.Setup(x => x.CreateProvider(It.IsAny<TopLevel>())).Returns(() => Mock.Of<IStorageProvider>());
            return HeadlessAppBuilder.BuildAvaloniaApp().With(factory.Object);
        }
    }
}
