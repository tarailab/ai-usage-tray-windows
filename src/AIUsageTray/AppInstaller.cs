using System.Diagnostics;
using Microsoft.Win32;

namespace AIUsageTray;

internal static class AppInstaller
{
    internal const string RunValueName = "AIUsageTray";
    internal const string GitHubUrl = "https://github.com/tarailab/ai-usage-tray-windows";
    internal static string InstallDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AIUsageTray");
    internal static string InstalledExe => Path.Combine(InstallDirectory, "AIUsageTray.exe");
    internal static string DataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AIUsageTray");

    internal static bool IsRunningInstalledCopy() =>
        Path.GetFullPath(Environment.ProcessPath ?? string.Empty)
            .Equals(Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase);

    internal static string Install()
    {
        Directory.CreateDirectory(InstallDirectory);
        Directory.CreateDirectory(DataDirectory);
        string source = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot locate the running app.");
        if (!Path.GetFullPath(source).Equals(Path.GetFullPath(InstalledExe), StringComparison.OrdinalIgnoreCase))
        {
            StopInstalledCopyForUpdate();
            File.Copy(source, InstalledExe, true);
        }
        SetRunAtStartup(true);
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
        return key?.GetValue(RunValueName) is string value &&
               value.Contains("AIUsageTray.exe", StringComparison.OrdinalIgnoreCase);
    }

    internal static void SetRunAtStartup(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (enabled) key.SetValue(RunValueName, $"\"{InstalledExe}\"");
        else key.DeleteValue(RunValueName, false);
    }

    internal static void OpenGitHub() => Process.Start(new ProcessStartInfo(GitHubUrl) { UseShellExecute = true });

    internal static void PrepareUninstall(bool removeSettings)
    {
        SetRunAtStartup(false);
        string script = Path.Combine(Path.GetTempPath(), $"AIUsageTray-uninstall-{Guid.NewGuid():N}.cmd");
        string dataLine = removeSettings ? $"rmdir /s /q \"{DataDirectory}\"\r\n" : string.Empty;
        File.WriteAllText(script,
            "@echo off\r\n" +
            "timeout /t 2 /nobreak >nul\r\n" +
            $"rmdir /s /q \"{InstallDirectory}\"\r\n" +
            dataLine +
            "del /q \"%~f0\"\r\n");
        Process.Start(new ProcessStartInfo("cmd.exe", $"/d /c \"\"{script}\"\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        });
    }
}
