using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;

namespace MvvmDialogs.Samples.PhotoCraft;

// Starts the PhotoCraft process and owns its private control connection and files.
// The path to the desktop PhotoCraft executable.
internal class PhotoCraftProcess(string executable) : IPhotoCraftProcess
{
    private const string ExecutableCommand = "photocraft";
    private const string WindowsExecutable = ExecutableCommand + ".exe";
    private const string MacBundleExecutable = "Contents/MacOS/PhotoCraft";
    private const string MacInstallPath = "/Applications/PhotoCraft.app/" + MacBundleExecutable;
    private DirectoryInfo? _directory;
    private Process? _process;
    private PhotoCraftControlClient? _client;

        public string Files { get; private set; } = string.Empty;

        public bool IsRunning => _client != null && _process is { HasExited: false };

    // Gets the usual executable path or command for this platform.
    internal static string GetDefaultExecutable() => OperatingSystem.IsWindows() ? GetWindowsInstallPath() :
        OperatingSystem.IsMacOS() ? MacInstallPath : ExecutableCommand;

    // Resolves an executable path or a command on PATH.
    public static string? FindExecutable(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) ||
            (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()))
        {
            return null;
        }

        var executableName = path.Trim();
        if (OperatingSystem.IsWindows() && !Path.HasExtension(executableName))
        {
            executableName += ".exe";
        }
        if (OperatingSystem.IsMacOS() && Path.TrimEndingDirectorySeparator(executableName).EndsWith(".app", StringComparison.OrdinalIgnoreCase))
        {
            executableName = Path.Combine(executableName, MacBundleExecutable);
        }
        if (Path.IsPathRooted(executableName) || Path.GetFileName(executableName) != executableName)
        {
            if (File.Exists(executableName))
            {
                return Path.GetFullPath(executableName);
            }
            if (executableName != GetDefaultExecutable())
            {
                return null;
            }
            executableName = OperatingSystem.IsWindows() ? WindowsExecutable : ExecutableCommand;
        }

        else if (OperatingSystem.IsWindows() && executableName.Equals(WindowsExecutable, StringComparison.OrdinalIgnoreCase))
        {
            var installed = GetWindowsInstallPath();
            if (File.Exists(installed))
            {
                return installed;
            }
        }
        foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(
                     Path.PathSeparator,
                     StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var candidate = Path.Combine(directory, executableName);
            if (File.Exists(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        if (!OperatingSystem.IsMacOS() || executableName != ExecutableCommand)
        {
            return null;
        }
        const string macApp = "PhotoCraft.app/" + MacBundleExecutable;
        var userApp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Applications", macApp);
        return File.Exists(MacInstallPath) ? MacInstallPath : File.Exists(userApp) ? userApp : null;
    }

    // Use the installer directory under this machine's Program Files folder.
    private static string GetWindowsInstallPath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolderOption.DoNotVerify),
            "ArtCraft",
            "PhotoCraft",
            WindowsExecutable);

        public async Task StartAsync()
    {
        var directory = _directory = Directory.CreateTempSubdirectory("mvvm-dialogs-photocraft-");
        var tokenPath = Path.Combine(directory.FullName, "control.token");
        Files = directory.CreateSubdirectory("files").FullName;
        var port = GetAvailablePort();
        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false
        };
        if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
        {
            info.ArgumentList.Add("--new-instance");
        }

        foreach (var argument in new[]
                 {
                     "--control", port.ToString(CultureInfo.InvariantCulture), "--control-token-file", tokenPath, "--automation-read-root", Files, "--automation-write-root", Files
                 })
        {
            info.ArgumentList.Add(argument);
        }
        info.Environment["PHOTOCRAFT_CONFIG_DIR"] = directory.CreateSubdirectory("config").FullName;
        _process = Process.Start(info) ?? throw new IOException("Could not start PhotoCraft.");

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            while (!timeout.IsCancellationRequested)
            {
                if (_process.HasExited)
                {
                    throw new IOException($"PhotoCraft exited during startup (code {_process.ExitCode}).");
                }
                if (File.Exists(tokenPath))
                {
                    var token = (await File.ReadAllTextAsync(tokenPath, timeout.Token)).Trim();
                    if (token.Length > 0)
                    {
                        var client = new PhotoCraftControlClient(port, token);
                        try
                        {
                            await client.CallAsync("ui.inspect", null, timeout.Token);
                            _client = client;
                            break;
                        }
                        catch (SocketException)
                        {
                            // The token can be written before PhotoCraft starts listening.
                        }
                        catch (IOException) when (_process.HasExited)
                        {
                            throw new IOException($"PhotoCraft exited during startup (code {_process.ExitCode}).");
                        }
                    }
                }
                await Task.Delay(100, timeout.Token);
            }
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            throw new TimeoutException("PhotoCraft did not open its control port.");
        }
        if (_client == null)
        {
            throw new TimeoutException("PhotoCraft did not open its control port.");
        }
    }

        public Task<JsonElement> CallAsync(string method, object? parameters) =>
        _client!.CallAsync(method, parameters, CancellationToken.None);

        public Task WaitForExitAsync() => _process!.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));

        public async Task ReleaseAsync(bool stopProcess)
    {
        if (_process is { HasExited: false } process)
        {
            if (!stopProcess)
            {
                return;
            }
            process.Kill();
            await process.WaitForExitAsync();
        }

        _process?.Dispose();
        _process = null;
        _client = null;
        if (_directory != null)
        {
            await DeleteWorkingDirectoryAsync(_directory);
            _directory = null;
        }
    }

    // Windows can retain handles to the working directory briefly after process exit.
    private static async Task DeleteWorkingDirectoryAsync(DirectoryInfo directory)
    {
        for (var attempt = 0;; attempt++)
        {
            try
            {
                directory.Delete(recursive: true);
                return;
            }
            catch (IOException) when (attempt < 4)
            {
                await Task.Delay(100);
            }
        }
    }

    private static int GetAvailablePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
