using System.Text.Json;

namespace AIUsageTray;

internal static class ClaudeUsageReader
{
    private static readonly (string Key, string ShortKey, string Label, TimeSpan? Window)[] Definitions =
    [
        ("five_hour", "fh", "5-hour session", TimeSpan.FromHours(5)),
        ("seven_day", "sd", "7-day total", TimeSpan.FromDays(7)),
        ("fable", "7d_oi", "7-day Fable", TimeSpan.FromDays(7)),
        ("seven_day_opus", "so", "7-day Opus", TimeSpan.FromDays(7)),
        ("seven_day_sonnet", "sn", "7-day Sonnet", TimeSpan.FromDays(7)),
        ("seven_day_oauth_apps", "oa", "7-day OAuth apps", TimeSpan.FromDays(7)),
        ("seven_day_cowork", "cw", "7-day Cowork", TimeSpan.FromDays(7)),
        ("seven_day_omelette", "om", "7-day Claude Design", TimeSpan.FromDays(7)),
        ("omelette_promotional", "op", "Promotional limit", null),
        ("extra_usage", "xu", "Extra usage", null)
    ];

    internal static ClaudeSnapshot Read(AppSettings settings, string? historyPath = null,
        DateTimeOffset? nowOverride = null)
    {
        DateTimeOffset now = nowOverride ?? DateTimeOffset.Now;
        try
        {
            string? path = historyPath ?? FindNewestHistoryFile();
            if (path is null || !File.Exists(path))
                return new([], path, now,
                    "No Claude Desktop usage cache found. Open Claude Desktop and keep it signed in.");

            string json;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                       FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream)) json = reader.ReadToEnd();
            using JsonDocument document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("samples", out JsonElement samplesElement) ||
                samplesElement.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("Claude's usage history has an unexpected format.");

            var samples = new List<UsageSample>();
            foreach (JsonElement element in samplesElement.EnumerateArray())
            {
                if (!element.TryGetProperty("t", out JsonElement t) || !t.TryGetInt64(out long milliseconds)) continue;
                string? org = element.TryGetProperty("org", out JsonElement orgEl) && orgEl.ValueKind == JsonValueKind.String
                    ? orgEl.GetString() : null;
                if (!element.TryGetProperty("u", out JsonElement usage) || usage.ValueKind != JsonValueKind.Object) continue;
                var values = new Dictionary<string, double>(StringComparer.Ordinal);
                foreach (JsonProperty property in usage.EnumerateObject())
                    if (property.Value.TryGetDouble(out double value)) values[property.Name] = value;
                samples.Add(new(DateTimeOffset.FromUnixTimeMilliseconds(milliseconds), org, values));
            }

            if (samples.Count == 0) return new([], path, now, "Claude's usage cache contains no samples yet.");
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
                metrics.Add(new("fable", "7-day Fable", double.NaN, samples[^1].Time,
                    fallback, fallback is not null));
            }

            metrics = metrics.OrderBy(x => Array.FindIndex(Definitions, d => d.Key == x.Key)).ToList();
            return new(metrics, path, now,
                metrics.Count == 0 ? "No recognized usage limits were found in Claude's cache." : null);
        }
        catch (Exception ex) { return new([], historyPath, now, ex.Message); }
    }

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
