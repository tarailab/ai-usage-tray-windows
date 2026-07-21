using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AIUsageTray;

internal static class CodexUsageReader
{
    internal static string DefaultSessionsRoot => Path.Combine(
        Environment.GetEnvironmentVariable("USERPROFILE")
            ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex", "sessions");

    internal static CodexSnapshot Read(string? sessionsRoot = null, DateTimeOffset? nowOverride = null)
    {
        DateTimeOffset now = nowOverride ?? DateTimeOffset.Now;
        string root = sessionsRoot ?? DefaultSessionsRoot;
        try
        {
            if (!Directory.Exists(root)) return new([], 0, 0, null, null, null, null, now,
                "No local Codex sessions found. Open Codex and use it once.");

            IEnumerable<string> files = Directory.EnumerateFiles(root, "*.jsonl", SearchOption.AllDirectories)
                .OrderByDescending(File.GetLastWriteTimeUtc).Take(12);
            TokenEvent? newest = null;
            string? source = null;
            foreach (string file in files)
            {
                TokenEvent? candidate = ReadLatestTokenEvent(file);
                if (candidate is not null && (newest is null || candidate.Timestamp > newest.Timestamp))
                {
                    newest = candidate;
                    source = file;
                }
            }
            if (newest is null) return new([], 0, 0, null, null, null, null, now,
                "No Codex usage event found yet. Use Codex once, then refresh.");

            var limits = new List<CodexLimit>();
            AddLimit(limits, newest.Primary, "Primary");
            AddLimit(limits, newest.Secondary, "Secondary");
            AddLimit(limits, newest.Individual, "Individual");
            return new(limits, newest.TotalTokens, newest.LastTurnTokens, newest.ContextWindow,
                newest.PlanType, newest.Timestamp, source, now,
                limits.Count == 0 ? "The latest Codex event has no active rate-limit window." : null);
        }
        catch (Exception ex) { return new([], 0, 0, null, null, null, null, now, ex.Message); }
    }

    private static void AddLimit(List<CodexLimit> limits, LimitData? data, string fallback)
    {
        if (data is null) return;
        string label = data.WindowMinutes switch
        {
            300 => "5-hour session",
            1440 => "24-hour limit",
            10080 => "7-day total",
            _ when data.WindowMinutes > 0 && data.WindowMinutes % 1440 == 0 => $"{data.WindowMinutes / 1440}-day limit",
            _ when data.WindowMinutes > 0 && data.WindowMinutes % 60 == 0 => $"{data.WindowMinutes / 60}-hour limit",
            _ => fallback
        };
        limits.Add(new(label, Math.Clamp(data.UsedPercent, 0, 100), data.WindowMinutes,
            data.ResetsAt is null ? null : DateTimeOffset.FromUnixTimeSeconds(data.ResetsAt.Value)));
    }

    private static TokenEvent? ReadLatestTokenEvent(string path)
    {
        const int chunkSize = 64 * 1024;
        const int maxScanBytes = 32 * 1024 * 1024;
        const int maxCandidateLineBytes = 1024 * 1024;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (stream.Length == 0) return null;

        byte[] chunk = new byte[chunkSize];
        var reversedLine = new List<byte>(4096);
        bool lineTooLarge = false;
        long position = stream.Length;
        int scanned = 0;
        while (position > 0 && scanned < maxScanBytes)
        {
            int count = (int)Math.Min(chunkSize, position);
            position -= count;
            stream.Position = position;
            int read = 0;
            while (read < count)
            {
                int amount = stream.Read(chunk, read, count - read);
                if (amount == 0) break;
                read += amount;
            }

            for (int i = read - 1; i >= 0 && scanned < maxScanBytes; i--, scanned++)
            {
                if (chunk[i] == (byte)'\n')
                {
                    TokenEvent? result = lineTooLarge ? null : ParseReversedCandidate(reversedLine);
                    reversedLine.Clear();
                    lineTooLarge = false;
                    if (result is not null) return result;
                }
                else if (!lineTooLarge)
                {
                    if (reversedLine.Count < maxCandidateLineBytes) reversedLine.Add(chunk[i]);
                    else lineTooLarge = true;
                }
            }
        }
        return lineTooLarge ? null : ParseReversedCandidate(reversedLine);
    }

    private static TokenEvent? ParseReversedCandidate(List<byte> reversedLine)
    {
        if (reversedLine.Count == 0) return null;
        reversedLine.Reverse();
        string line = Encoding.UTF8.GetString(reversedLine.ToArray()).TrimEnd('\r');
        if (!line.Contains("\"type\":\"token_count\"", StringComparison.Ordinal)) return null;
        return ParseTokenEvent(line);
    }

    private static TokenEvent? ParseTokenEvent(string line)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(line);
            JsonElement root = doc.RootElement;
            if (!root.TryGetProperty("timestamp", out JsonElement timestampEl) ||
                !DateTimeOffset.TryParse(timestampEl.GetString(), CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal, out DateTimeOffset timestamp)) return null;
            if (!root.TryGetProperty("payload", out JsonElement payload)) return null;
            long total = 0, last = 0;
            long? context = null;
            if (payload.TryGetProperty("info", out JsonElement info))
            {
                if (info.TryGetProperty("total_token_usage", out JsonElement totals)) total = ReadInt64(totals, "total_tokens");
                if (info.TryGetProperty("last_token_usage", out JsonElement lastUsage)) last = ReadInt64(lastUsage, "total_tokens");
                if (info.TryGetProperty("model_context_window", out JsonElement contextEl) && contextEl.TryGetInt64(out long c)) context = c;
            }
            LimitData? primary = null, secondary = null, individual = null;
            string? plan = null;
            if (payload.TryGetProperty("rate_limits", out JsonElement rateLimits) && rateLimits.ValueKind == JsonValueKind.Object)
            {
                primary = ParseLimit(rateLimits, "primary");
                secondary = ParseLimit(rateLimits, "secondary");
                individual = ParseLimit(rateLimits, "individual_limit");
                if (rateLimits.TryGetProperty("plan_type", out JsonElement planEl) && planEl.ValueKind == JsonValueKind.String) plan = planEl.GetString();
            }
            return new(timestamp, total, last, context, plan, primary, secondary, individual);
        }
        catch (JsonException) { return null; }
    }

    private static long ReadInt64(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out JsonElement value) && value.TryGetInt64(out long result) ? result : 0;

    private static LimitData? ParseLimit(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.Object) return null;
        if (!value.TryGetProperty("used_percent", out JsonElement usedEl) || !usedEl.TryGetDouble(out double used)) return null;
        int window = value.TryGetProperty("window_minutes", out JsonElement windowEl) && windowEl.TryGetInt32(out int w) ? w : 0;
        long? reset = value.TryGetProperty("resets_at", out JsonElement resetEl) && resetEl.TryGetInt64(out long r) ? r : null;
        return new(used, window, reset);
    }

    private sealed record LimitData(double UsedPercent, int WindowMinutes, long? ResetsAt);
    private sealed record TokenEvent(DateTimeOffset Timestamp, long TotalTokens, long LastTurnTokens,
        long? ContextWindow, string? PlanType, LimitData? Primary, LimitData? Secondary, LimitData? Individual);
}
