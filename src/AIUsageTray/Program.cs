namespace AIUsageTray;

internal static class Program
{
    internal const string AppName = "AI Usage Tray";

    [STAThread]
    private static void Main(string[] args)
    {
        bool install = args.Contains("--install", StringComparer.OrdinalIgnoreCase) ||
                       args.Contains("--install-silent", StringComparer.OrdinalIgnoreCase);
        bool silent = args.Contains("--install-silent", StringComparer.OrdinalIgnoreCase);
        bool portable = args.Contains("--portable", StringComparer.OrdinalIgnoreCase);

        if (install)
        {
            InstallAndLaunch(silent);
            return;
        }

        if (!portable && !AppInstaller.IsRunningInstalledCopy())
        {
            ApplicationConfiguration.Initialize();
            DialogResult choice = MessageBox.Show(
                "Install AI Usage Tray for this Windows account?\n\n" +
                "Recommended: it will start quietly with Windows and can be removed at any time.\n\n" +
                "Choose No to run it once without installing.",
                AppName, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Information,
                MessageBoxDefaultButton.Button1);
            if (choice == DialogResult.Cancel) return;
            if (choice == DialogResult.Yes)
            {
                InstallAndLaunch(false);
                return;
            }
        }

        using var mutex = new Mutex(true, "Local\\AIUsageTray-E2992F55", out bool firstInstance);
        if (!firstInstance) return;
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }

    private static void InstallAndLaunch(bool silent)
    {
        try
        {
            string installed = AppInstaller.Install();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(installed)
            {
                UseShellExecute = true,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
            });
            if (!silent)
                MessageBox.Show("Installed. Look for the usage icons by the Windows clock. " +
                                "You can hide either provider from the right-click menu.",
                    AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            if (!silent)
                MessageBox.Show($"Installation failed:\n\n{ex.Message}", AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.ExitCode = 1;
        }
    }
}
