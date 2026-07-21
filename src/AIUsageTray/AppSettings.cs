using System.Text.Json;

namespace AIUsageTray;

internal sealed record AppSettings(DayOfWeek? ClaudeWeeklyResetDay = null,
    TimeSpan? ClaudeWeeklyResetTime = null, bool NoProvidersHelpShown = false)
{
    internal static string SettingsPath => Path.Combine(AppInstaller.DataDirectory, "settings.json");

    internal static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new();
        }
        catch { return new(); }
    }

    internal void Save()
    {
        Directory.CreateDirectory(AppInstaller.DataDirectory);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }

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
