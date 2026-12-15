using System.Runtime.InteropServices;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using Forms = System.Windows.Forms;

namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

[Collection(nameof(WpfCollection))]
[Trait("Category", "Integration")]
public class NativeDialogTests(WpfSession session)
{
    [Theory(Explicit = true)]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    public Task ShowMessageBoxAsync_TwoRequests_ShowsExpectedNumberOfBoxes(bool concurrent, int expectedVisible) =>
        session.RunAsync(async () =>
        {
            var model = new FakeWindowOwner();
            var owner = new Window { DataContext = model };
            var service = new DialogService(new DialogManager { AllowConcurrentDialogs = concurrent });
            owner.Show();
            try
            {
                var handle = owner.AsWrapper().Win32Window.Handle;
                var prompts = Task.WhenAll(service.ShowMessageBoxAsync(model, "First"), service.ShowMessageBoxAsync(model, "Second"));
                var peak = 0;
                var elapsed = System.Diagnostics.Stopwatch.StartNew();
                while (!prompts.IsCompleted)
                {
                    await Task.Delay(50);
                    var visible = new List<IntPtr>();
                    EnumWindows((window, _) =>
                    {
                        if (GetWindow(window, GwOwner) == handle && IsWindowVisible(window))
                        {
                            visible.Add(window);
                        }
                        return true;
                    }, IntPtr.Zero);
                    peak = Math.Max(peak, visible.Count);
                    // Close the topmost box first, even if a regression leaves the other one hidden.
                    if (visible.Count > 0 && (peak >= expectedVisible || elapsed.Elapsed >= TimeSpan.FromSeconds(2)))
                    {
                        SendMessage(visible[0], WmClose, IntPtr.Zero, IntPtr.Zero);
                    }
                }
                await prompts;
                Assert.Equal(expectedVisible, peak);
            }
            finally
            {
                owner.Close();
            }
        });

    [Fact(Explicit = true)]
    public Task ShowOpenFileDialog_NativePicker_MapsFiltersAndOpenOptions() => session.RunAsync(() =>
    {
        var images = new FileFilter("Images", [".png", "jpg"]);
        var settings = new WpfOpenFileDialogSettings
        {
            Title = "Select images",
            Filters = [new FileFilter("All files", "*"), images],
            SuggestedFileType = images,
            SelectedFileType = images,
            AllowMultiple = true,
            ShowReadOnly = true,
            ReadOnlyChecked = true,
            AddExtension = false,
            CheckFileExists = false,
            CheckPathExists = false
        };

        var dialog = InspectPicker<Forms.OpenFileDialog>(settings, (service, owner) =>
            Assert.Null(service.ShowOpenFileDialog(owner, settings)));

        Assert.Equal(settings.Title, dialog.Title);
        Assert.Equal("All files (*.*)|*.*|Images (*.png;*.jpg)|*.png;*.jpg", dialog.Filter);
        Assert.Equal(2, dialog.FilterIndex);
        Assert.True(dialog.Multiselect);
        Assert.True(dialog.ShowReadOnly);
        Assert.True(dialog.ReadOnlyChecked);
        Assert.False(dialog.AddExtension);
        Assert.False(dialog.CheckFileExists);
        Assert.False(dialog.CheckPathExists);
        Assert.Null(settings.SelectedFileType);
    });

    [Fact(Explicit = true)]
    public Task ShowSaveFileDialog_NativePicker_MapsSaveOptionsAndKeepsDefaultForAmbiguousFilter() => session.RunAsync(() =>
    {
        var settings = new WpfSaveFileDialogSettings
        {
            Filters = [new FileFilter("Text", "txt"), new FileFilter("Text", "md")],
            SuggestedFileType = new FileFilter("Text", "md"),
            SuggestedFileName = "notes.md",
            DefaultExtension = ".md",
            CreatePrompt = true,
            ShowOverwritePrompt = false,
            DereferenceLinks = false
        };

        var dialog = InspectPicker<Forms.SaveFileDialog>(settings, (service, owner) =>
            Assert.Null(service.ShowSaveFileDialog(owner, settings)));

        Assert.Equal(1, dialog.FilterIndex);
        Assert.Equal("md", dialog.DefaultExt);
        Assert.Equal("notes.md", dialog.FileName);
        Assert.True(dialog.CreatePrompt);
        Assert.False(dialog.OverwritePrompt);
        Assert.False(dialog.DereferenceLinks);
        Assert.Null(settings.SelectedFileType);
    });

    // Send the common-dialog Help notification to our owner while its modal picker is active.
    // The public HelpRequest callback supplies the configured Windows Forms dialog.
    private static T InspectPicker<T>(FileDialogSettings settings, Action<DialogService, INotifyPropertyChanged> show)
        where T : Forms.FileDialog
    {
        var model = new FakeWindowOwner();
        var owner = new Window { DataContext = model };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        object? picker = null;
        settings.HelpRequest = (sender, _) => picker = sender;
        owner.Show();
        var handle = owner.AsWrapper().Win32Window.Handle;
        timer.Tick += (_, _) =>
        {
            var active = GetWindow(handle, GwEnabledPopup);
            if (active != IntPtr.Zero && GetWindow(active, GwOwner) == handle)
            {
                timer.Stop();
                SendMessage(handle, RegisterWindowMessage("commdlg_help"), active, IntPtr.Zero);
                SendMessage(active, WmClose, IntPtr.Zero, IntPtr.Zero);
            }
        };
        try
        {
            timer.Start();
            show(new DialogService(new DialogManager()), model);
            return Assert.IsType<T>(picker);
        }
        finally
        {
            timer.Stop();
            owner.Close();
        }
    }

    private const uint GwOwner = 4;
    private const uint GwEnabledPopup = 6;
    private const uint WmClose = 0x0010;

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr param);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr param);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint command);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string message);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
