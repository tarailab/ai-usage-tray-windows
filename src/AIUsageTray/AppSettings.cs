using System.Text.Json;

namespace AIUsageTray;

internal enum TrayIconSelection
{
    Claude,
    Codex,
    Both
}

internal sealed record AppSettings
{
    private const long MaxSettingsBytes = 64 * 1024;
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        MaxDepth = 16
    };

    public AppSettings() { }

    internal AppSettings(DayOfWeek? claudeWeeklyResetDay, TimeSpan? claudeWeeklyResetTime)
    {
        ClaudeWeeklyResetDay = claudeWeeklyResetDay;
        ClaudeWeeklyResetTime = claudeWeeklyResetTime;
    }

    public DayOfWeek? ClaudeWeeklyResetDay { get; init; }
    public TimeSpan? ClaudeWeeklyResetTime { get; init; }
    public bool NoProvidersHelpShown { get; init; }
    public bool ClaudeTrayIconVisible { get; init; } = true;
    public bool CodexTrayIconVisible { get; init; } = true;

    internal static string SettingsPath => Path.Combine(AppInstaller.DataDirectory, "settings.json");

    internal static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new();
            var info = new FileInfo(SettingsPath);
            if (info.Length > MaxSettingsBytes) return new();
            AppSettings loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath),
                SerializerOptions) ?? new();
            return loaded.EnsureVisibleIcon();
        }
        catch { return new(); }
    }

    internal void Save()
    {
        Directory.CreateDirectory(AppInstaller.DataDirectory);
        string temporary = Path.Combine(AppInstaller.DataDirectory, $".settings-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream))
                writer.Write(JsonSerializer.Serialize(EnsureVisibleIcon(), SerializerOptions));
            File.Move(temporary, SettingsPath, true);
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    internal AppSettings EnsureVisibleIcon() => ClaudeTrayIconVisible || CodexTrayIconVisible
        ? this
        : this with { ClaudeTrayIconVisible = true, CodexTrayIconVisible = true };

    internal TrayIconSelection TrayIconSelection => (ClaudeTrayIconVisible, CodexTrayIconVisible) switch
    {
        (true, false) => TrayIconSelection.Claude,
        (false, true) => TrayIconSelection.Codex,
        _ => TrayIconSelection.Both
    };

    internal AppSettings WithTrayIconSelection(TrayIconSelection selection) => selection switch
    {
        TrayIconSelection.Claude => this with { ClaudeTrayIconVisible = true, CodexTrayIconVisible = false },
        TrayIconSelection.Codex => this with { ClaudeTrayIconVisible = false, CodexTrayIconVisible = true },
        _ => this with { ClaudeTrayIconVisible = true, CodexTrayIconVisible = true }
    };

    internal DateTimeOffset? NextClaudeWeeklyReset(DateTimeOffset now)
    {
        if (ClaudeWeeklyResetDay is null || ClaudeWeeklyResetTime is null) return null;
        DateTime local = now.LocalDateTime;
        int days = ((int)ClaudeWeeklyResetDay.Value - (int)local.DayOfWeek + 7) % 7;
        DateTime candidate = local.Date.AddDays(days).Add(ClaudeWeeklyResetTime.Value);
        if (candidate <= local) candidate = candidate.AddDays(7);
        return new DateTimeOffset(candidate);
    }
}
