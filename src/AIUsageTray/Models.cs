namespace AIUsageTray;

using System.Globalization;

internal enum ProviderState
{
    Ready,
    Stale,
    Waiting,
    NotDetected,
    Error
}

internal sealed record ProviderStatus(ProviderState State, string Label, string Guidance,
    string? DataRoot = null)
{
    internal bool HasUsableData => State is ProviderState.Ready or ProviderState.Stale;

    internal static ProviderStatus Ready(string? dataRoot) =>
        new(ProviderState.Ready, "Ready", "Local usage data is available.", dataRoot);
}

internal sealed record ClaudeMetric(string Key, string Label, double Utilization,
    DateTimeOffset ObservedAt, DateTimeOffset? ResetAt, bool ResetIsFallback = false)
{
    internal bool IsAvailable => !double.IsNaN(Utilization);
    internal double Remaining => IsAvailable ? Math.Clamp(100 - Utilization, 0, 100) : double.NaN;
}

internal sealed record ClaudeSnapshot(IReadOnlyList<ClaudeMetric> Metrics, string? SourcePath,
    DateTimeOffset CheckedAt, string? Error, ProviderStatus Status)
{
    internal static ClaudeSnapshot Empty(string message) => new([], null, DateTimeOffset.Now, null,
        new(ProviderState.Waiting, "Checking Claude…", message));
}

internal sealed record CodexLimit(string Label, double UsedPercent, int WindowMinutes, DateTimeOffset? ResetsAt)
{
    internal double Remaining => Math.Clamp(100 - UsedPercent, 0, 100);
}

internal sealed record CodexSnapshot(IReadOnlyList<CodexLimit> Limits, long TotalTokens, long LastTurnTokens,
    long? ContextWindow, string? PlanType, DateTimeOffset? ObservedAt, string? SourcePath,
    DateTimeOffset CheckedAt, string? Error, ProviderStatus Status)
{
    internal static CodexSnapshot Empty(string message) => new([], 0, 0, null, null, null, null,
        DateTimeOffset.Now, null, new(ProviderState.Waiting, "Checking Codex…", message));
}

internal static class TimeFormatting
{
    internal static string Age(DateTimeOffset time, DateTimeOffset? nowOverride = null)
    {
        TimeSpan age = (nowOverride ?? DateTimeOffset.Now) - time;
        if (age < TimeSpan.Zero) age = TimeSpan.Zero;
        if (age.TotalSeconds < 60) return "just now";
        if (age.TotalMinutes < 60) return $"{Math.Floor(age.TotalMinutes):0}m ago";
        return $"{Math.Floor(age.TotalHours):0}h {age.Minutes}m ago";
    }

    internal static string Number(long value) => value switch
    {
        >= 1_000_000 => $"{value / 1_000_000d:0.00}M",
        >= 1_000 => $"{value / 1_000d:0.#}K",
        _ => value.ToString("N0", CultureInfo.CurrentCulture)
    };

    internal static string Reset(DateTimeOffset resetAt, DateTimeOffset now, bool fallback = false)
    {
        TimeSpan remaining = resetAt - now;
        long totalMinutes = Math.Max(0, (long)Math.Ceiling(remaining.TotalMinutes));
        long hours = totalMinutes / 60;
        long minutes = totalMinutes % 60;
        string countdown = hours > 0 ? $"{hours}h {minutes} min" : $"{minutes} min";
        DateTime localReset = resetAt.LocalDateTime;
        string day = localReset.Date == now.LocalDateTime.Date ? string.Empty : $"{localReset:ddd} ";
        string localTime = localReset.ToString("t", CultureInfo.CurrentCulture);
        return $"Resets in {countdown}  ·  {day}{localTime}" + (fallback ? " (fallback)" : string.Empty);
    }
}
