using System.Diagnostics;

namespace AIUsageTray;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private const int EdgeGap = 12, StackGap = 8;
    private readonly NotifyIcon claudeIcon;
    private readonly NotifyIcon codexIcon;
    private readonly ClaudeStatsForm claudeHover = new(false);
    private readonly ClaudeStatsForm claudeOverlay = new(true);
    private readonly CodexStatsForm codexHover = new(false);
    private readonly CodexStatsForm codexOverlay = new(true);
    private readonly HotkeyWindow hotkeys = new();
    private readonly System.Windows.Forms.Timer refreshTimer = new() { Interval = 30_000 };
    private readonly System.Windows.Forms.Timer hoverTimer = new() { Interval = 500 };
    private ClaudeSnapshot claude = ClaudeSnapshot.Empty("Waiting for Claude usage data…");
    private CodexSnapshot codex = CodexSnapshot.Empty("Waiting for Codex usage data…");
    private AppSettings settings = AppSettings.Load();
    private Icon? claudeGeneratedIcon;
    private Icon? codexGeneratedIcon;
    private DateTime claudeMouseMove;
    private DateTime codexMouseMove;
    private bool refreshInProgress;

    internal TrayApplicationContext()
    {
        claudeGeneratedIcon = TrayIconRenderer.Create(null, false, UsageProvider.Claude);
        codexGeneratedIcon = TrayIconRenderer.Create(null, false, UsageProvider.Codex);
        claudeIcon = new NotifyIcon
        {
            Icon = claudeGeneratedIcon,
            Text = string.Empty,
            Visible = true,
            ContextMenuStrip = BuildMenu(UsageProvider.Claude)
        };
        codexIcon = new NotifyIcon
        {
            Icon = codexGeneratedIcon,
            Text = string.Empty,
            Visible = true,
            ContextMenuStrip = BuildMenu(UsageProvider.Codex)
        };
        claudeIcon.DoubleClick += (_, _) => ToggleClaudeOverlay();
        codexIcon.DoubleClick += (_, _) => ToggleCodexOverlay();
        claudeIcon.MouseMove += (_, _) => { claudeMouseMove = DateTime.UtcNow; ShowClaudeHover(); };
        codexIcon.MouseMove += (_, _) => { codexMouseMove = DateTime.UtcNow; ShowCodexHover(); };

        hotkeys.ClaudePressed += ToggleClaudeOverlay;
        hotkeys.CodexPressed += ToggleCodexOverlay;
        if (!hotkeys.ClaudeRegistered || !hotkeys.CodexRegistered)
        {
            claudeIcon.BalloonTipTitle = Program.AppName;
            claudeIcon.BalloonTipText = "One or more shortcuts are already in use. Double-click either tray icon instead.";
            claudeIcon.BalloonTipIcon = ToolTipIcon.Warning;
            claudeIcon.ShowBalloonTip(6000);
        }

        refreshTimer.Tick += async (_, _) => await RefreshAsync();
        refreshTimer.Start();
        hoverTimer.Tick += (_, _) =>
        {
            HideHoverWhenIdle(claudeHover, claudeMouseMove);
            HideHoverWhenIdle(codexHover, codexMouseMove);
        };
        hoverTimer.Start();
        _ = RefreshAsync();
    }

    private ContextMenuStrip BuildMenu(UsageProvider provider)
    {
        var menu = new ContextMenuStrip();
        string shortcut = provider == UsageProvider.Claude ? "Ctrl+Alt+C" : "Ctrl+Alt+O";
        menu.Items.Add($"Show / hide overlay    {shortcut}", null, (_, _) =>
        {
            if (provider == UsageProvider.Claude) ToggleClaudeOverlay(); else ToggleCodexOverlay();
        });
        menu.Items.Add("Refresh now", null, async (_, _) => await RefreshAsync());
        if (provider == UsageProvider.Claude)
            menu.Items.Add("Weekly reset fallback…", null, (_, _) => ConfigureWeeklyReset());
        menu.Items.Add(new ToolStripSeparator());
        var startup = new ToolStripMenuItem("Start with Windows")
        {
            Checked = AppInstaller.IsRunAtStartupEnabled(),
            CheckOnClick = true
        };
        startup.CheckedChanged += (_, _) =>
        {
            try { AppInstaller.SetRunAtStartup(startup.Checked); }
            catch (Exception ex)
            {
                startup.Checked = !startup.Checked;
                MessageBox.Show(ex.Message, Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        menu.Items.Add(startup);
        menu.Items.Add(provider == UsageProvider.Claude ? "Open Claude usage folder" : "Open Codex sessions folder",
            null, (_, _) => OpenSourceFolder(provider));
        menu.Items.Add("GitHub · @tarailab", null, (_, _) => AppInstaller.OpenGitHub());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("About and privacy", null, (_, _) => ShowAbout());
        menu.Items.Add("Uninstall…", null, (_, _) => Uninstall());
        menu.Items.Add("Exit both icons", null, (_, _) => ExitThread());
        return menu;
    }

    private async Task RefreshAsync()
    {
        if (refreshInProgress) return;
        refreshInProgress = true;
        try
        {
            settings = AppSettings.Load();
            Task<ClaudeSnapshot> claudeTask = Task.Run(() => ClaudeUsageReader.Read(settings));
            Task<CodexSnapshot> codexTask = Task.Run(() => CodexUsageReader.Read());
            await Task.WhenAll(claudeTask, codexTask);
            claude = claudeTask.Result;
            codex = codexTask.Result;
            UpdateUi();
        }
        finally { refreshInProgress = false; }
    }

    private void UpdateUi()
    {
        double? claudePercent = claude.Metrics.FirstOrDefault(x => x.Key == "five_hour")?.Utilization;
        double? codexPercent = codex.Limits.FirstOrDefault()?.UsedPercent;
        claudeGeneratedIcon?.Dispose(); codexGeneratedIcon?.Dispose();
        claudeGeneratedIcon = TrayIconRenderer.Create(claudePercent, claude.Error is not null, UsageProvider.Claude);
        codexGeneratedIcon = TrayIconRenderer.Create(codexPercent, codex.Error is not null, UsageProvider.Codex);
        claudeIcon.Icon = claudeGeneratedIcon; codexIcon.Icon = codexGeneratedIcon;
        claudeIcon.Text = string.Empty; codexIcon.Text = string.Empty;
        claudeHover.UpdateSnapshot(claude); claudeOverlay.UpdateSnapshot(claude);
        codexHover.UpdateSnapshot(codex); codexOverlay.UpdateSnapshot(codex);
        if (claudeOverlay.Visible) PlaceClaude(claudeOverlay, true);
        if (codexOverlay.Visible) PlaceCodex(codexOverlay, claudeOverlay.Height, true);
    }

    private void ShowClaudeHover() { claudeHover.UpdateSnapshot(claude); PlaceClaude(claudeHover, false); }
    private void ShowCodexHover() { codexHover.UpdateSnapshot(codex); PlaceCodex(codexHover, claudeHover.Height, false); }
    private void ToggleClaudeOverlay()
    {
        if (claudeOverlay.Visible) claudeOverlay.Hide();
        else { claudeOverlay.UpdateSnapshot(claude); PlaceClaude(claudeOverlay, true); }
    }
    private void ToggleCodexOverlay()
    {
        if (codexOverlay.Visible) codexOverlay.Hide();
        else { codexOverlay.UpdateSnapshot(codex); PlaceCodex(codexOverlay, claudeOverlay.Height, true); }
    }

    private static void PlaceClaude(StatsFormBase form, bool activate)
    {
        Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
        form.ShowAt(new Point(work.Right - form.Width - EdgeGap, work.Bottom - form.Height - EdgeGap), activate);
    }

    private static void PlaceCodex(StatsFormBase form, int claudeHeight, bool activate)
    {
        Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
        form.ShowAt(new Point(work.Right - form.Width - EdgeGap,
            work.Bottom - EdgeGap - claudeHeight - StackGap - form.Height), activate);
    }

    private static void HideHoverWhenIdle(Form form, DateTime lastMove)
    {
        if (!form.Visible) return;
        if (!form.Bounds.Contains(Cursor.Position) && DateTime.UtcNow - lastMove > TimeSpan.FromSeconds(7)) form.Hide();
    }

    private void ConfigureWeeklyReset()
    {
        using var dialog = new WeeklyResetDialog(settings);
        if (dialog.ShowDialog() != DialogResult.OK) return;
        settings = dialog.Result;
        settings.Save();
        _ = RefreshAsync();
    }

    private void OpenSourceFolder(UsageProvider provider)
    {
        string? folder = provider == UsageProvider.Claude
            ? Path.GetDirectoryName(claude.SourcePath)
            : CodexUsageReader.DefaultSessionsRoot;
        if (folder is null || !Directory.Exists(folder))
        {
            MessageBox.Show("The local data folder has not been created yet. Open the corresponding app and use it once.",
                Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
    }

    private static void ShowAbout() => MessageBox.Show(
        "AI Usage Tray for Windows · v0.1.0\n\n" +
        "Two tray icons, one quiet native process. Reads existing local Claude Desktop and Codex usage files.\n\n" +
        "Privacy: no credentials, cookies, API keys, telemetry, or network requests are used. " +
        "The GitHub link opens only when you click it.\n\nIndependent project by @tarailab.",
        Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);

    private void Uninstall()
    {
        DialogResult choice = MessageBox.Show(
            "Remove AI Usage Tray from this Windows account?\n\n" +
            "Yes: remove the app and its small settings file.\n" +
            "No: remove the app but keep settings for a future reinstall.\n" +
            "Cancel: keep everything.",
            "Uninstall AI Usage Tray", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (choice == DialogResult.Cancel) return;
        AppInstaller.PrepareUninstall(choice == DialogResult.Yes);
        ExitThread();
    }

    protected override void ExitThreadCore()
    {
        refreshTimer.Stop(); hoverTimer.Stop(); hotkeys.Dispose();
        claudeIcon.Visible = false; codexIcon.Visible = false;
        claudeIcon.Dispose(); codexIcon.Dispose();
        claudeGeneratedIcon?.Dispose(); codexGeneratedIcon?.Dispose();
        claudeHover.Dispose(); claudeOverlay.Dispose(); codexHover.Dispose(); codexOverlay.Dispose();
        base.ExitThreadCore();
    }
}
