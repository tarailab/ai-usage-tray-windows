using System.Diagnostics;
using Microsoft.Win32;

namespace AIUsageTray;

internal static class AppInstaller
{
    internal const string RunValueName = "AIUsageTray";
    internal const string GitHubUrl = "https://github.com/tarailab/ai-usage-tray-windows";
    private static string LocalAppDataRoot
    {
        get
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
                throw new InvalidOperationException("Windows Local AppData could not be resolved safely.");
            return Path.GetFullPath(root);
        }
    }

    internal static string InstallDirectory => Path.Combine(
        LocalAppDataRoot, "Programs", "AIUsageTray");
    internal static string InstalledExe => Path.Combine(InstallDirectory, "AIUsageTray.exe");
    internal static string DataDirectory => Path.Combine(
        LocalAppDataRoot, "AIUsageTray");

    internal static bool IsRunningInstalledCopy() =>
        Path.GetFullPath(Environment.ProcessPath ?? string.Empty)
            .Equals(Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase);

    internal static string Install()
    {
        EnsureManagedPath(InstallDirectory);
        EnsureManagedPath(DataDirectory);
        bool firstInstall = !File.Exists(InstalledExe);
        Directory.CreateDirectory(InstallDirectory);
        Directory.CreateDirectory(DataDirectory);
        string source = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot locate the running app.");
        if (!Path.GetFullPath(source).Equals(Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase))
        {
            StopInstalledCopyForUpdate();
            File.Copy(source, InstalledExe, true);
        }
        if (firstInstall) SetRunAtStartup(true);
        return InstalledExe;
    }

    private static void StopInstalledCopyForUpdate()
    {
        foreach (Process process in Process.GetProcessesByName("AIUsageTray"))
        {
            using (process)
            {
                try
                {
                    string? path = process.MainModule?.FileName;
                    if (path is null || !Path.GetFullPath(path).Equals(Path.GetFullPath(InstalledExe),
                            StringComparison.OrdinalIgnoreCase)) continue;
                    process.Kill();
                    if (!process.WaitForExit(5000))
                        throw new IOException("The installed copy did not close in time. Exit it from the tray and try again.");
                }
                catch (InvalidOperationException) { }
            }
        }
    }

    internal static bool IsRunAtStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        return IsExpectedRunValue(key?.GetValue(RunValueName) as string);
    }

    internal static bool IsExpectedRunValue(string? value)
    {
        string expected = $"\"{InstalledExe}\"";
        return value is not null && string.Equals(value.Trim(), expected, StringComparison.OrdinalIgnoreCase);
    }

    internal static void SetRunAtStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (enabled) key.SetValue(RunValueName, $"\"{InstalledExe}\"");
        else key.DeleteValue(RunValueName, false);
    }

    internal static void OpenGitHub()
    {
        try { Process.Start(new ProcessStartInfo(GitHubUrl) { UseShellExecute = true }); }
        catch (Exception ex)
        {
            MessageBox.Show($"GitHub could not be opened.\n\n{ex.Message}", Program.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal static void PrepareUninstall(bool removeSettings)
    {
        EnsureManagedPath(InstallDirectory);
        EnsureManagedPath(DataDirectory);
        bool startupWasEnabled = IsRunAtStartupEnabled();
        string script = Path.Combine(Path.GetTempPath(), $"AIUsageTray-uninstall-{Guid.NewGuid():N}.cmd");
        try
        {
            SetRunAtStartup(false);
            string installDirectory = EscapeBatchPath(InstallDirectory);
            string dataDirectory = EscapeBatchPath(DataDirectory);
            string dataLine = removeSettings ? $"rmdir /s /q \"{dataDirectory}\"\r\n" : string.Empty;
            File.WriteAllText(script,
                "@echo off\r\n" +
                "timeout /t 2 /nobreak >nul\r\n" +
                $"rmdir /s /q \"{installDirectory}\"\r\n" +
                dataLine +
                "del /q \"%~f0\"\r\n");
            var startInfo = new ProcessStartInfo("cmd.exe")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            startInfo.ArgumentList.Add("/d");
            startInfo.ArgumentList.Add("/c");
            startInfo.ArgumentList.Add(script);
            Process.Start(startInfo);
        }
        catch
        {
            if (startupWasEnabled) SetRunAtStartup(true);
            try { if (File.Exists(script)) File.Delete(script); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    internal static string EscapeBatchPath(string path) => path.Replace("%", "%%", StringComparison.Ordinal);

    private static void EnsureManagedPath(string path)
    {
        string root = LocalAppDataRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                      Path.DirectorySeparatorChar;
        string candidate = Path.GetFullPath(path);
        if (!candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing a file operation outside Windows Local AppData.");
    }
}
