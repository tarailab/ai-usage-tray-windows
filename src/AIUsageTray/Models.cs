namespace AIUsageTray;

internal sealed record ClaudeMetric(string Key, string Label, double Utilization,
    DateTimeOffset ObservedAt, DateTimeOffset? ResetAt, bool ResetIsFallback = false)
{
    internal bool IsAvailable => !double.IsNaN(Utilization);
    internal double Remaining => IsAvailable ? Math.Clamp(100 - Utilization, 0, 100) : double.NaN;
}

internal sealed record ClaudeSnapshot(IReadOnlyList<ClaudeMetric> Metrics, string? SourcePath,
    DateTimeOffset CheckedAt, string? Error)
{
    internal static ClaudeSnapshot Empty(string error) => new([], null, DateTimeOffset.Now, error);
}

internal sealed record CodexLimit(string Label, double UsedPercent, int WindowMinutes, DateTimeOffset? ResetsAt)
{
    internal double Remaining => Math.Clamp(100 - UsedPercent, 0, 100);
}

internal sealed record CodexSnapshot(IReadOnlyList<CodexLimit> Limits, long TotalTokens, long LastTurnTokens,
    long? ContextWindow, string? PlanType, DateTimeOffset? ObservedAt, string? SourcePath,
    DateTimeOffset CheckedAt, string? Error)
{
    internal static CodexSnapshot Empty(string error) => new([], 0, 0, null, null, null, null, DateTimeOffset.Now, error);
}

internal static class TimeFormatting
{
    internal static string Age(DateTimeOffset time)
    {
        TimeSpan age = DateTimeOffset.Now - time;
        if (age < TimeSpan.Zero) age = TimeSpan.Zero;
        if (age.TotalSeconds < 60) return "just now";
        if (age.TotalMinutes < 60) return $"{Math.Floor(age.TotalMinutes):0}m ago";
        return $"{Math.Floor(age.TotalHours):0}h {age.Minutes}m ago";
    }

    internal static string Number(long value) => value switch
    {
        >= 1_000_000 => $"{value / 1_000_000d:0.00}M",
        >= 1_000 => $"{value / 1_000d:0.#}K",
        _ => value.ToString("N0")
    };
}
