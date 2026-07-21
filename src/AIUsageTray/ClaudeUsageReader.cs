using System.Text.Json;

namespace AIUsageTray;

internal static class ClaudeUsageReader
{
    private const long MaxHistoryBytes = 32L * 1024 * 1024;
    private const int MaxSamples = 50_000;
    private static readonly (string Key, string ShortKey, string Label, TimeSpan? Window)[] Definitions =
    [
        ("five_hour", "fh", "Current session", TimeSpan.FromHours(5)),
        ("seven_day", "sd", "All models", TimeSpan.FromDays(7)),
        ("fable", "7d_oi", "Fable", TimeSpan.FromDays(7)),
        ("seven_day_opus", "so", "7-day Opus", TimeSpan.FromDays(7)),
        ("seven_day_sonnet", "sn", "7-day Sonnet", TimeSpan.FromDays(7)),
        ("seven_day_oauth_apps", "oa", "7-day OAuth apps", TimeSpan.FromDays(7)),
        ("seven_day_cowork", "cw", "7-day Cowork", TimeSpan.FromDays(7)),
        ("seven_day_omelette", "om", "7-day Claude Design", TimeSpan.FromDays(7)),
        ("omelette_promotional", "op", "Promotional limit", null),
        ("extra_usage", "xu", "Extra usage", null)
    ];
    private static readonly HashSet<string> RecognizedShortKeys =
        Definitions.Select(x => x.ShortKey).ToHashSet(StringComparer.Ordinal);

    internal static ClaudeSnapshot Read(AppSettings settings, string? historyPath = null,
        DateTimeOffset? nowOverride = null, ClaudeInstallationEvidence? evidenceOverride = null)
    {
        DateTimeOffset now = nowOverride ?? DateTimeOffset.Now;
        try
        {
            string? path = historyPath ?? FindNewestHistoryFile();
            if (path is null || !File.Exists(path))
            {
                ClaudeInstallationEvidence evidence = evidenceOverride ?? ProviderDetection.DetectClaude();
                string? root = SafeDirectoryName(path);
                if (evidence.Desktop)
                    return Unavailable(now, path, ProviderState.Waiting, "Claude detected — waiting for usage data",
                        "Open Claude Desktop and its Usage screen once. This icon will update automatically.", root);
                if (evidence.Code)
                    return Unavailable(now, path, ProviderState.Waiting, "Claude Code detected — no percentage cache",
                        "The safe local percentages come from Claude Desktop. No login token is reused.", root);
                return Unavailable(now, path, ProviderState.NotDetected, "Claude not detected (optional)",
                    "Install or open Claude Desktop to activate this icon. Codex can still work by itself.", root);
            }

            string json;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                       FileShare.ReadWrite | FileShare.Delete))
            {
                if (stream.Length > MaxHistoryBytes)
                    throw new InvalidDataException("Claude's usage history is unexpectedly large.");
                using (var reader = new StreamReader(stream)) json = reader.ReadToEnd();
            }
            using JsonDocument document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 16 });
            if (!document.RootElement.TryGetProperty("samples", out JsonElement samplesElement) ||
                samplesElement.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("Claude's usage history has an unexpected format.");

            var samples = new List<UsageSample>();
            foreach (JsonElement element in samplesElement.EnumerateArray())
            {
                if (!element.TryGetProperty("t", out JsonElement t) || !t.TryGetInt64(out long milliseconds)) continue;
                string? org = element.TryGetProperty("org", out JsonElement orgEl) && orgEl.ValueKind == JsonValueKind.String
                    ? orgEl.GetString() : null;
                if (org is { Length: > 256 }) throw new InvalidDataException("Claude's organization identifier is invalid.");
                if (!element.TryGetProperty("u", out JsonElement usage) || usage.ValueKind != JsonValueKind.Object) continue;
                var values = new Dictionary<string, double>(StringComparer.Ordinal);
                foreach (JsonProperty property in usage.EnumerateObject())
                    if (RecognizedShortKeys.Contains(property.Name) && property.Value.TryGetDouble(out double value))
                        values[property.Name] = value;
                samples.Add(new(DateTimeOffset.FromUnixTimeMilliseconds(milliseconds), org, values));
                if (samples.Count > MaxSamples)
                    throw new InvalidDataException("Claude's usage history contains too many samples.");
            }

            if (samples.Count == 0)
                return Unavailable(now, path, ProviderState.Waiting, "Claude cache found — no samples yet",
                    "Open Claude Desktop's Usage screen, then choose Refresh now.", Path.GetDirectoryName(path));
            samples.Sort((a, b) => a.Time.CompareTo(b.Time));
            string? activeOrg = samples[^1].Org;
            List<UsageSample> active = samples.Where(x => x.Org == activeOrg).ToList();
            var metrics = new List<ClaudeMetric>();

            foreach (var definition in Definitions)
            {
                UsageSample? latest = active.LastOrDefault(x => x.Values.ContainsKey(definition.ShortKey));
                if (latest is null) continue;
                double value = latest.Values[definition.ShortKey];
                if (definition.Key == "extra_usage" && value <= 0) continue;
                DateTimeOffset? reset = InferReset(active, definition.ShortKey, definition.Window, now);
                bool fallback = false;
                if (reset is null && definition.Window == TimeSpan.FromDays(7))
                {
                    reset = settings.NextClaudeWeeklyReset(now);
                    fallback = reset is not null;
                }
                metrics.Add(new(definition.Key, definition.Label, Math.Clamp(value, 0, 100),
                    latest.Time, reset, fallback));
            }

            if (metrics.All(x => x.Key != "fable"))
            {
                DateTimeOffset? fallback = settings.NextClaudeWeeklyReset(now);
                metrics.Add(new("fable", "Fable", double.NaN, samples[^1].Time,
                    fallback, fallback is not null));
            }

            metrics = metrics.OrderBy(x => Array.FindIndex(Definitions, d => d.Key == x.Key)).ToList();
            if (!metrics.Any(x => x.IsAvailable))
                return Unavailable(now, path, ProviderState.Error, "Claude data format is not recognized",
                    "Claude may have changed its local format. Update AI Usage Tray or report this on GitHub.",
                    Path.GetDirectoryName(path), "No recognized usage limits were found in Claude's cache.");

            DateTimeOffset freshest = metrics.Where(x => x.IsAvailable).Max(x => x.ObservedAt);
            bool stale = now - freshest > TimeSpan.FromMinutes(20);
            ProviderStatus status = stale
                ? new(ProviderState.Stale, "Claude data is stale",
                    "Open Claude Desktop to refresh its local usage cache.", Path.GetDirectoryName(path))
                : ProviderStatus.Ready(Path.GetDirectoryName(path));
            return new(metrics, path, now, null, status);
        }
        catch (Exception ex)
        {
            return Unavailable(now, historyPath, ProviderState.Error, "Claude usage data could not be read",
                    "The file may be changing or its format may have changed. Refresh once, then report it if this persists.",
                SafeDirectoryName(historyPath), ex.Message);
        }
    }

    private static string? SafeDirectoryName(string? path)
    {
        if (path is null) return null;
        try { return Path.GetDirectoryName(path); }
        catch (ArgumentException) { return null; }
        catch (NotSupportedException) { return null; }
    }

    private static ClaudeSnapshot Unavailable(DateTimeOffset now, string? path, ProviderState state,
        string label, string guidance, string? dataRoot, string? error = null) =>
        new([], path, now, error, new(state, label, guidance, dataRoot));

    private static DateTimeOffset? InferReset(IReadOnlyList<UsageSample> samples, string key,
        TimeSpan? window, DateTimeOffset now)
    {
        if (window is null) return null;
        var values = samples.Where(x => x.Values.ContainsKey(key))
            .Select(x => (x.Time, Value: x.Values[key])).ToList();
        if (values.Count < 2) return null;
        DateTimeOffset? start = null;
        for (int i = 1; i < values.Count; i++)
        {
            bool fell = values[i].Value + 0.5 < values[i - 1].Value;
            bool startedFromZero = values[i - 1].Value <= 0.5 && values[i].Value > 0.5;
            if (fell || startedFromZero) start = values[i].Time;
        }
        if (start is null) return null;
        DateTimeOffset reset = start.Value + window.Value;
        while (reset <= now) reset += window.Value;
        return reset;
    }

    internal static string? FindNewestHistoryFile()
    {
        var candidates = new List<string>();
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        candidates.Add(Path.Combine(roaming, "Claude", "plan-usage-history.json"));
        string packages = Path.Combine(local, "Packages");
        if (Directory.Exists(packages))
        {
            try
            {
                foreach (string package in Directory.EnumerateDirectories(packages, "Claude_*", SearchOption.TopDirectoryOnly))
                    candidates.Add(Path.Combine(package, "LocalCache", "Roaming", "Claude", "plan-usage-history.json"));
            }
            catch (UnauthorizedAccessException) { }
        }
        return candidates.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
    }

    private sealed record UsageSample(DateTimeOffset Time, string? Org, IReadOnlyDictionary<string, double> Values);
}
