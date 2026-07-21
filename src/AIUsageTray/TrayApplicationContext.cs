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
    private readonly ToolStripMenuItem claudeStatusItem = new() { Enabled = false };
    private readonly ToolStripMenuItem codexStatusItem = new() { Enabled = false };
    private readonly List<ToolStripMenuItem> claudeVisibilityItems = [];
    private readonly List<ToolStripMenuItem> codexVisibilityItems = [];
    private readonly List<ToolStripMenuItem> startupItems = [];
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
    private bool refreshFailureNotified;

    internal TrayApplicationContext()
    {
        claudeGeneratedIcon = TrayIconRenderer.Create(null, ProviderState.Waiting, UsageProvider.Claude);
        codexGeneratedIcon = TrayIconRenderer.Create(null, ProviderState.Waiting, UsageProvider.Codex);
        claudeIcon = new NotifyIcon
        {
            Icon = claudeGeneratedIcon,
            Text = string.Empty,
            Visible = false,
            ContextMenuStrip = BuildMenu(UsageProvider.Claude, claudeStatusItem)
        };
        codexIcon = new NotifyIcon
        {
            Icon = codexGeneratedIcon,
            Text = string.Empty,
            Visible = false,
            ContextMenuStrip = BuildMenu(UsageProvider.Codex, codexStatusItem)
        };
        claudeIcon.DoubleClick += (_, _) => ToggleClaudeOverlay();
        codexIcon.DoubleClick += (_, _) => ToggleCodexOverlay();
        claudeIcon.MouseMove += (_, _) => { claudeMouseMove = DateTime.UtcNow; ShowClaudeHover(); };
        codexIcon.MouseMove += (_, _) => { codexMouseMove = DateTime.UtcNow; ShowCodexHover(); };
        ApplyTrayIconVisibility();

        hotkeys.ClaudePressed += ToggleClaudeOverlay;
        hotkeys.CodexPressed += ToggleCodexOverlay;
        if (!hotkeys.ClaudeRegistered || !hotkeys.CodexRegistered)
        {
            NotifyIcon visibleIcon = claudeIcon.Visible ? claudeIcon : codexIcon;
            visibleIcon.BalloonTipTitle = Program.AppName;
            visibleIcon.BalloonTipText = "One or more shortcuts are already in use. Double-click a visible tray icon instead.";
            visibleIcon.BalloonTipIcon = ToolTipIcon.Warning;
            visibleIcon.ShowBalloonTip(6000);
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

    private ContextMenuStrip BuildMenu(UsageProvider provider, ToolStripMenuItem statusItem)
    {
        var menu = new ContextMenuStrip();
        statusItem.Text = provider == UsageProvider.Claude ? "Claude: checking…" : "Codex: checking…";
        menu.Items.Add(statusItem);
        menu.Items.Add(new ToolStripSeparator());
        string shortcut = provider == UsageProvider.Claude ? "Ctrl+Alt+C" : "Ctrl+Alt+O";
        menu.Items.Add($"Show / hide overlay    {shortcut}", null, (_, _) =>
        {
            if (provider == UsageProvider.Claude) ToggleClaudeOverlay(); else ToggleCodexOverlay();
        });
        menu.Items.Add("Refresh now", null, async (_, _) => await RefreshAsync());
        if (provider == UsageProvider.Claude)
            menu.Items.Add("Weekly reset fallback…", null, (_, _) => ConfigureWeeklyReset());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(BuildTrayIconsMenu());
        var startup = new ToolStripMenuItem("Start with Windows")
        {
            Checked = AppInstaller.IsRunAtStartupEnabled()
        };
        startup.Click += (_, _) =>
        {
            try
            {
                AppInstaller.SetRunAtStartup(!AppInstaller.IsRunAtStartupEnabled());
                UpdateStartupMenuChecks();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdateStartupMenuChecks();
            }
        };
        startupItems.Add(startup);
        menu.Items.Add(startup);
        menu.Items.Add(provider == UsageProvider.Claude ? "Open Claude usage folder" : "Open Codex sessions folder",
            null, (_, _) => OpenSourceFolder(provider));
        menu.Items.Add("Detection details…", null, (_, _) => ShowDetectionDetails(provider));
        menu.Items.Add("Help and documentation · GitHub", null, (_, _) => AppInstaller.OpenGitHub());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("About and privacy", null, (_, _) => ShowAbout());
        menu.Items.Add("Uninstall…", null, (_, _) => Uninstall());
        menu.Items.Add("Exit AI Usage Tray", null, (_, _) => ExitThread());
        return menu;
    }

    private ToolStripMenuItem BuildTrayIconsMenu()
    {
        var parent = new ToolStripMenuItem("Visible tray icons");
        var claudeItem = new ToolStripMenuItem("Claude icon");
        var codexItem = new ToolStripMenuItem("Codex icon");
        claudeItem.Click += (_, _) => SetTrayIconVisibility(UsageProvider.Claude,
            !settings.ClaudeTrayIconVisible);
        codexItem.Click += (_, _) => SetTrayIconVisibility(UsageProvider.Codex,
            !settings.CodexTrayIconVisible);
        claudeVisibilityItems.Add(claudeItem);
        codexVisibilityItems.Add(codexItem);
        parent.DropDownItems.AddRange([claudeItem, codexItem]);
        return parent;
    }

    private void SetTrayIconVisibility(UsageProvider provider, bool visible)
    {
        bool claudeVisible = provider == UsageProvider.Claude ? visible : settings.ClaudeTrayIconVisible;
        bool codexVisible = provider == UsageProvider.Codex ? visible : settings.CodexTrayIconVisible;
        if (!claudeVisible && !codexVisible)
        {
            MessageBox.Show("Keep at least one tray icon visible so you can reopen settings and exit the app.",
                Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            UpdateTrayIconMenuChecks();
            return;
        }

        AppSettings updated = settings with
        {
            ClaudeTrayIconVisible = claudeVisible,
            CodexTrayIconVisible = codexVisible
        };
        try
        {
            updated.Save();
            settings = updated;
            if (!settings.ClaudeTrayIconVisible) claudeHover.Hide();
            if (!settings.CodexTrayIconVisible) codexHover.Hide();
            ApplyTrayIconVisibility();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"The tray icon setting could not be saved.\n\n{ex.Message}", Program.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            UpdateTrayIconMenuChecks();
        }
    }

    private void ApplyTrayIconVisibility()
    {
        settings = settings.EnsureVisibleIcon();
        if (claudeIcon.Visible != settings.ClaudeTrayIconVisible)
            claudeIcon.Visible = settings.ClaudeTrayIconVisible;
        if (codexIcon.Visible != settings.CodexTrayIconVisible)
            codexIcon.Visible = settings.CodexTrayIconVisible;
        UpdateTrayIconMenuChecks();
    }

    private void UpdateTrayIconMenuChecks()
    {
        foreach (ToolStripMenuItem item in claudeVisibilityItems)
            item.Checked = settings.ClaudeTrayIconVisible;
        foreach (ToolStripMenuItem item in codexVisibilityItems)
            item.Checked = settings.CodexTrayIconVisible;
    }

    private void UpdateStartupMenuChecks()
    {
        bool enabled = AppInstaller.IsRunAtStartupEnabled();
        foreach (ToolStripMenuItem item in startupItems) item.Checked = enabled;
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
            refreshFailureNotified = false;
        }
        catch (Exception ex)
        {
            if (refreshFailureNotified) return;
            refreshFailureNotified = true;
            NotifyIcon visibleIcon = claudeIcon.Visible ? claudeIcon : codexIcon;
            visibleIcon.BalloonTipTitle = Program.AppName;
            string message = $"Refresh failed safely: {ex.Message}";
            visibleIcon.BalloonTipText = message[..Math.Min(200, message.Length)];
            visibleIcon.BalloonTipIcon = ToolTipIcon.Warning;
            visibleIcon.ShowBalloonTip(6000);
        }
        finally { refreshInProgress = false; }
    }

    private void UpdateUi()
    {
        double? claudePercent = claude.Metrics.FirstOrDefault(x => x.Key == "five_hour")?.Utilization;
        double? codexPercent = codex.Limits.Count == 0 ? null : codex.Limits[0].UsedPercent;
        claudeGeneratedIcon?.Dispose(); codexGeneratedIcon?.Dispose();
        claudeGeneratedIcon = TrayIconRenderer.Create(claudePercent, claude.Status.State, UsageProvider.Claude);
        codexGeneratedIcon = TrayIconRenderer.Create(codexPercent, codex.Status.State, UsageProvider.Codex);
        claudeIcon.Icon = claudeGeneratedIcon; codexIcon.Icon = codexGeneratedIcon;
        claudeIcon.Text = string.Empty; codexIcon.Text = string.Empty;
        claudeStatusItem.Text = $"Claude: {claude.Status.Label}";
        codexStatusItem.Text = $"Codex: {codex.Status.Label}";
        ApplyTrayIconVisibility();
        claudeHover.UpdateSnapshot(claude); claudeOverlay.UpdateSnapshot(claude);
        codexHover.UpdateSnapshot(codex); codexOverlay.UpdateSnapshot(codex);
        if (claudeOverlay.Visible) PlaceClaude(claudeOverlay, true);
        if (codexOverlay.Visible) PlaceCodex(codexOverlay, claudeOverlay.Height, true);
        ShowNoProvidersHelpOnce();
    }

    private void ShowNoProvidersHelpOnce()
    {
        if (settings.NoProvidersHelpShown || claude.Status.HasUsableData || codex.Status.HasUsableData) return;
        settings = settings with { NoProvidersHelpShown = true };
        try { settings.Save(); }
        catch { /* The one-time explanation should not prevent monitoring. */ }
        MessageBox.Show(
            "AI Usage Tray is running, but neither provider has local usage data yet.\n\n" +
            "That is okay — Claude and Codex are both optional. Open Claude Desktop's Usage screen, " +
            "or open Codex and use it once. " +
            "Its gray dash icon will turn into a percentage automatically.\n\n" +
            "Right-click either icon to see its exact detection status.",
            Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        try
        {
            dialog.Result.Save();
            settings = dialog.Result;
            _ = RefreshAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"The reset setting could not be saved.\n\n{ex.Message}", Program.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OpenSourceFolder(UsageProvider provider)
    {
        string? folder = provider == UsageProvider.Claude
            ? claude.Status.DataRoot
            : codex.Status.DataRoot;
        if (folder is null || !Directory.Exists(folder))
        {
            MessageBox.Show("The local data folder has not been created yet. Open the corresponding app and use it once.",
                Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var explorer = new ProcessStartInfo("explorer.exe") { UseShellExecute = true };
        explorer.ArgumentList.Add(folder);
        try { Process.Start(explorer); }
        catch (Exception ex)
        {
            MessageBox.Show($"The data folder could not be opened.\n\n{ex.Message}", Program.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowDetectionDetails(UsageProvider provider)
    {
        ProviderStatus status = provider == UsageProvider.Claude ? claude.Status : codex.Status;
        string? source = provider == UsageProvider.Claude ? claude.SourcePath : codex.SourcePath;
        DateTimeOffset checkedAt = provider == UsageProvider.Claude ? claude.CheckedAt : codex.CheckedAt;
        string? error = provider == UsageProvider.Claude ? claude.Error : codex.Error;
        string name = provider == UsageProvider.Claude ? "Claude" : "Codex";
        MessageBox.Show(
            $"State: {status.Label}\n\n" +
            $"Data folder: {status.DataRoot ?? "Not found yet"}\n" +
            $"Source file: {source ?? "Not found yet"}\n" +
            $"Last check: {checkedAt.LocalDateTime:G}\n\n" +
            $"{status.Guidance}" + (error is null ? string.Empty : $"\n\nTechnical detail: {error}"),
            $"{name} detection details", MessageBoxButtons.OK,
            status.State == ProviderState.Error ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
    }

    private static void ShowAbout() => MessageBox.Show(
        "AI Usage Tray for Windows · v0.1.0\n\n" +
        "Up to two tray icons, one quiet native process. Reads existing local Claude Desktop and Codex usage files.\n\n" +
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
        try
        {
            AppInstaller.PrepareUninstall(choice == DialogResult.Yes);
            ExitThread();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Uninstall could not be started.\n\n{ex.Message}", Program.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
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
