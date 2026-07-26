using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using AIUsageTray;

string fixtures = Path.Combine(AppContext.BaseDirectory, "fixtures");
string claudeFixture = Path.Combine(fixtures, "claude-plan-usage-history.json");
string codexFixture = Path.Combine(fixtures, "codex-sessions");
var now = new DateTimeOffset(2026, 7, 21, 13, 10, 0, TimeSpan.FromHours(3));
var settings = new AppSettings(DayOfWeek.Wednesday, new TimeSpan(21, 59, 0));
AppSettings migratedSettings = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(
    "{\"ClaudeWeeklyResetDay\":3,\"ClaudeWeeklyResetTime\":\"21:59:00\"}") ?? throw new InvalidOperationException();
Assert(migratedSettings.ClaudeTrayIconVisible && migratedSettings.CodexTrayIconVisible,
    "Existing settings files must migrate to both tray icons visible by default.");
AppSettings recoveredVisibility = new AppSettings
{
    ClaudeTrayIconVisible = false,
    CodexTrayIconVisible = false
}.EnsureVisibleIcon();
Assert(recoveredVisibility.ClaudeTrayIconVisible && recoveredVisibility.CodexTrayIconVisible,
    "Invalid settings must not leave the app with no way to reopen its tray menu.");
Assert(new AppSettings().WithTrayIconSelection(TrayIconSelection.Claude).TrayIconSelection ==
       TrayIconSelection.Claude, "Claude-only tray selection must be exclusive.");
Assert(new AppSettings().WithTrayIconSelection(TrayIconSelection.Codex).TrayIconSelection ==
       TrayIconSelection.Codex, "Codex-only tray selection must be exclusive.");
Assert(new AppSettings { ClaudeTrayIconVisible = false, CodexTrayIconVisible = false }
           .WithTrayIconSelection(TrayIconSelection.Both).TrayIconSelection == TrayIconSelection.Both,
    "Both tray selection must restore both icons.");
Assert(AppInstaller.IsExpectedRunValue($"\"{AppInstaller.InstalledExe}\"") &&
       !AppInstaller.IsExpectedRunValue($"cmd.exe /c start \"\" \"{AppInstaller.InstalledExe}\""),
    "Startup detection must accept only the exact per-user app command.");
Assert(AppInstaller.EscapeBatchPath(@"C:\Users\100%Real\App") == @"C:\Users\100%%Real\App",
    "Uninstall paths must escape batch variable markers.");

ClaudeSnapshot claude = ClaudeUsageReader.Read(settings, claudeFixture, now);
Assert(claude.Error is null, $"Claude fixture error: {claude.Error}");
Assert(claude.Status.State == ProviderState.Ready, "Current Claude fixture should be ready.");
ClaudeSnapshot staleClaude = ClaudeUsageReader.Read(settings, claudeFixture, now.AddHours(1));
Assert(staleClaude.Status.State == ProviderState.Stale && staleClaude.Metrics.Count == claude.Metrics.Count,
    "Old Claude data should be classified as stale while retaining its percentages.");
ClaudeMetric fiveHour = claude.Metrics.Single(x => x.Key == "five_hour");
ClaudeMetric weekly = claude.Metrics.Single(x => x.Key == "seven_day");
ClaudeMetric fable = claude.Metrics.Single(x => x.Key == "fable");
Assert(fiveHour.Utilization == 42, "Claude five-hour percentage was not parsed.");
Assert(weekly.Utilization == 18, "Claude weekly percentage was not parsed.");
Assert(fiveHour.Label == "Current session" && weekly.Label == "All models" && fable.Label == "Fable",
    "Claude labels should mirror the wording in Claude's Usage screen.");
Assert(weekly.ResetIsFallback && weekly.ResetAt?.DayOfWeek == DayOfWeek.Wednesday &&
       weekly.ResetAt?.Hour == 21 && weekly.ResetAt?.Minute == 59,
    "Configured Claude weekly fallback was not applied.");
Assert(!fable.IsAvailable, "Fixture should expose Fable as locally unavailable.");
ClaudeSnapshot noFallback = ClaudeUsageReader.Read(new AppSettings(), claudeFixture, now);
Assert(noFallback.Metrics.Single(x => x.Key == "seven_day").ResetAt is null,
    "A public default must not guess an account-specific weekly reset.");

CodexSnapshot codex = CodexUsageReader.Read(codexFixture, now);
Assert(codex.Error is null, $"Codex fixture error: {codex.Error}");
Assert(codex.Status.State == ProviderState.Ready, "Current Codex fixture should be ready.");
Assert(codex.Limits.Count == 1 && Math.Abs(codex.Limits[0].UsedPercent - 12.5) < 0.001,
    "Codex rate limit was not parsed.");
Assert(codex.TotalTokens == 125000 && codex.LastTurnTokens == 9000,
    "Codex token counters were not parsed.");
Assert(codex.PlanType == "plus" && codex.ContextWindow == 258400,
    "Codex plan/context metadata was not parsed.");

DateTimeOffset resetTestNow = new(2026, 7, 21, 10, 0, 0, TimeSpan.Zero);
DateTimeOffset resetTestAt = resetTestNow.AddHours(13).AddMinutes(5);
string resetText = TimeFormatting.Reset(resetTestAt, resetTestNow);
Assert(resetText.Contains("Resets in 13h 5 min") &&
       resetText.Contains(resetTestAt.LocalDateTime.ToString("t", System.Globalization.CultureInfo.CurrentCulture)),
    "Reset text should combine a relative countdown with the Windows short-time format.");
Assert(TimeFormatting.Reset(resetTestNow.AddMinutes(35), resetTestNow).Contains("Resets in 35 min"),
    "Sub-hour reset text should match Claude's concise wording.");

string temporaryRoot = Path.Combine(Path.GetTempPath(), $"AIUsageTray-tests-{Guid.NewGuid():N}");
try
{
    Directory.CreateDirectory(temporaryRoot);
    string largeTail = Path.Combine(temporaryRoot, "large-tail.jsonl");
    File.Copy(Path.Combine(codexFixture, "2026", "07", "21", "rollout-fixture.jsonl"), largeTail);
    File.AppendAllText(largeTail, new string('x', 1_100_000) + Environment.NewLine);
    CodexSnapshot behindLargeLine = CodexUsageReader.Read(temporaryRoot, now);
    Assert(behindLargeLine.Limits.Count == 1 && behindLargeLine.TotalTokens == 125000,
        "Reverse scanner did not find usage before a large non-usage event.");
    string boundedPlanRoot = Path.Combine(temporaryRoot, "bounded-plan");
    Directory.CreateDirectory(boundedPlanRoot);
    string fixtureLine = File.ReadAllText(Path.Combine(codexFixture, "2026", "07", "21", "rollout-fixture.jsonl"));
    File.WriteAllText(Path.Combine(boundedPlanRoot, "plan.jsonl"),
        fixtureLine.Replace("\"plus\"", $"\"{new string('p', 100)}\"", StringComparison.Ordinal));
    CodexSnapshot boundedPlan = CodexUsageReader.Read(boundedPlanRoot, now);
    Assert(boundedPlan.PlanType?.Length == 32, "Untrusted Codex display strings must be bounded.");

    string nullableCodexRoot = Path.Combine(temporaryRoot, "nullable-codex");
    Directory.CreateDirectory(nullableCodexRoot);
    File.WriteAllText(Path.Combine(nullableCodexRoot, "nullable-info.jsonl"),
        "{\"timestamp\":\"2026-07-21T12:00:00Z\",\"type\":\"token_count\",\"payload\":{\"info\":null,\"rate_limits\":{\"primary\":{\"used_percent\":12.5,\"window_minutes\":10080,\"resets_at\":1785000000}}}}" + Environment.NewLine);
    CodexSnapshot nullableCodex = CodexUsageReader.Read(nullableCodexRoot, now);
    Assert(nullableCodex.Error is null && nullableCodex.Limits.Count == 1,
        "Nullable fields in a Codex token event must not abort usage monitoring.");

    string missingClaudePath = Path.Combine(temporaryRoot, "missing-claude.json");
    ClaudeSnapshot noClaude = ClaudeUsageReader.Read(settings, missingClaudePath, now,
        new ClaudeInstallationEvidence(false, false));
    Assert(noClaude.Status.State == ProviderState.NotDetected && noClaude.Error is null,
        "A missing optional Claude installation must be calm, not an error.");
    ClaudeSnapshot codeOnly = ClaudeUsageReader.Read(settings, missingClaudePath, now,
        new ClaudeInstallationEvidence(false, true));
    Assert(codeOnly.Status.State == ProviderState.Waiting && codeOnly.Status.Label.Contains("Claude Code"),
        "Claude Code-only detection should explain the Desktop percentage boundary.");
    ClaudeSnapshot desktopWaiting = ClaudeUsageReader.Read(settings, missingClaudePath, now,
        new ClaudeInstallationEvidence(true, false));
    Assert(desktopWaiting.Status.State == ProviderState.Waiting,
        "Claude Desktop without a cache should wait for first usage.");

    string corruptClaudePath = Path.Combine(temporaryRoot, "corrupt-claude.json");
    File.WriteAllText(corruptClaudePath, "{not-json");
    ClaudeSnapshot corruptClaude = ClaudeUsageReader.Read(settings, corruptClaudePath, now,
        new ClaudeInstallationEvidence(true, false));
    Assert(corruptClaude.Status.State == ProviderState.Error && corruptClaude.Error is not null,
        "Corrupt Claude data should be the exceptional exclamation state.");
    string unknownClaudePath = Path.Combine(temporaryRoot, "unknown-claude.json");
    File.WriteAllText(unknownClaudePath,
        "{\"samples\":[{\"t\":1784628060000,\"org\":\"fixture\",\"u\":{\"future_key\":1}}]}");
    ClaudeSnapshot unknownClaude = ClaudeUsageReader.Read(settings, unknownClaudePath, now,
        new ClaudeInstallationEvidence(true, false));
    Assert(unknownClaude.Status.State == ProviderState.Error,
        "A Claude cache with no recognized percentage must not crash or pretend to be ready.");
    string oversizedClaudePath = Path.Combine(temporaryRoot, "oversized-claude.json");
    using (var oversized = new FileStream(oversizedClaudePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        oversized.SetLength(32L * 1024 * 1024 + 1);
    ClaudeSnapshot oversizedClaude = ClaudeUsageReader.Read(settings, oversizedClaudePath, now,
        new ClaudeInstallationEvidence(true, false));
    Assert(oversizedClaude.Status.State == ProviderState.Error &&
           oversizedClaude.Error?.Contains("unexpectedly large") == true,
        "Oversized Claude data must be rejected before it is loaded into memory.");

    string missingCodexRoot = Path.Combine(temporaryRoot, "missing-codex", "sessions");
    CodexSnapshot noCodex = CodexUsageReader.Read(missingCodexRoot, now, false);
    Assert(noCodex.Status.State == ProviderState.NotDetected && noCodex.Error is null,
        "A missing optional Codex installation must be calm, not an error.");
    CodexSnapshot codexWaiting = CodexUsageReader.Read(missingCodexRoot, now, true);
    Assert(codexWaiting.Status.State == ProviderState.Waiting,
        "Detected Codex without sessions should wait for first usage.");
    CodexSnapshot brokenCodexPath = CodexUsageReader.Read("\0", now, true);
    Assert(brokenCodexPath.Status.State == ProviderState.Error && brokenCodexPath.Error is not null,
        "An invalid Codex data path should be the exceptional exclamation state.");

    string customHome = Path.Combine(temporaryRoot, "custom codex home");
    CodexLocation customLocation = ProviderDetection.ResolveCodexLocationFromValues($"\"{customHome}\"", "ignored");
    Assert(customLocation.IsCustom && customLocation.Home == Path.GetFullPath(customHome) &&
           customLocation.SessionsRoot == Path.Combine(Path.GetFullPath(customHome), "sessions"),
        "CODEX_HOME should accept quoted paths and resolve its sessions directory.");
    CodexLocation defaultLocation = ProviderDetection.ResolveCodexLocationFromValues(null, temporaryRoot);
    Assert(!defaultLocation.IsCustom && defaultLocation.Home == Path.Combine(temporaryRoot, ".codex"),
        "Codex should fall back to the current Windows profile only when CODEX_HOME is absent.");
    string? previousCodexHome = Environment.GetEnvironmentVariable("CODEX_HOME", EnvironmentVariableTarget.Process);
    try
    {
        Environment.SetEnvironmentVariable("CODEX_HOME", customHome, EnvironmentVariableTarget.Process);
        CodexSnapshot missingCustomHome = CodexUsageReader.Read(null, now, false);
        Assert(missingCustomHome.Status.State == ProviderState.Error &&
               missingCustomHome.Status.Label.Contains("CODEX_HOME"),
            "An explicitly configured missing CODEX_HOME must not silently fall back.");
    }
    finally
    {
        Environment.SetEnvironmentVariable("CODEX_HOME", previousCodexHome, EnvironmentVariableTarget.Process);
    }

    Assert(noClaude.Status.State == ProviderState.NotDetected && noCodex.Status.State == ProviderState.NotDetected,
        "The neither-provider matrix should keep both providers optional.");
    Assert(claude.Status.HasUsableData && !noCodex.Status.HasUsableData,
        "Claude-only state should retain Claude data and a calm Codex placeholder.");
    Assert(!noClaude.Status.HasUsableData && codex.Status.HasUsableData,
        "Codex-only state should retain Codex data and a calm Claude placeholder.");
}
finally
{
    if (Directory.Exists(temporaryRoot)) Directory.Delete(temporaryRoot, true);
}

using (Icon claudeIcon = TrayIconRenderer.Create(42, ProviderState.Ready, UsageProvider.Claude))
using (Icon codexIcon = TrayIconRenderer.Create(12.5, ProviderState.Ready, UsageProvider.Codex))
using (Icon missingIcon = TrayIconRenderer.Create(null, ProviderState.NotDetected, UsageProvider.Codex))
using (Icon errorIcon = TrayIconRenderer.Create(null, ProviderState.Error, UsageProvider.Claude))
{
    Assert(claudeIcon.Width > 0 && codexIcon.Width > 0 && missingIcon.Width > 0 && errorIcon.Width > 0,
        "Ready, optional, and error tray icons did not render.");
}
Color claudeBackground = TrayIconRenderer.BackgroundColor(UsageProvider.Claude);
Color codexBackground = TrayIconRenderer.BackgroundColor(UsageProvider.Codex);
Assert(claudeBackground != codexBackground, "Provider tray backgrounds must be visually distinct.");
Assert(ContrastRatio(claudeBackground, Color.White) >= 7 &&
       ContrastRatio(codexBackground, Color.White) >= 7,
    "White tray percentages must retain at least 7:1 contrast on both provider backgrounds.");
Assert(ContrastRatio(claudeBackground, TrayIconRenderer.NormalAccentColor(UsageProvider.Claude)) >= 3 &&
       ContrastRatio(codexBackground, TrayIconRenderer.NormalAccentColor(UsageProvider.Codex)) >= 3,
    "Normal perimeter bars must retain at least 3:1 contrast on provider backgrounds.");

if (args.Contains("--render-docs"))
{
    Exception? renderFailure = null;
    var renderThread = new Thread(() =>
    {
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            RenderDocumentationImages(claude, codex);
        }
        catch (Exception ex) { renderFailure = ex; }
        finally { Application.ExitThread(); }
    });
    renderThread.SetApartmentState(ApartmentState.STA);
    renderThread.Start();
    renderThread.Join();
    if (renderFailure is not null)
    {
        Console.Error.WriteLine($"FAIL: documentation renderer: {renderFailure}");
        Environment.ExitCode = 1;
        return;
    }
}
Console.WriteLine("PASS: fixtures, security bounds, settings migration, provider states, paths, icons, and metadata");

static void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static double ContrastRatio(Color first, Color second)
{
    double firstLuminance = RelativeLuminance(first);
    double secondLuminance = RelativeLuminance(second);
    return (Math.Max(firstLuminance, secondLuminance) + 0.05) /
           (Math.Min(firstLuminance, secondLuminance) + 0.05);
}

static double RelativeLuminance(Color color) =>
    0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

static double Linear(byte channel)
{
    double value = channel / 255d;
    return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
}

static void RenderDocumentationImages(ClaudeSnapshot claude, CodexSnapshot codex)
{
    string repository = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    string output = Path.Combine(repository, "docs", "images");
    Directory.CreateDirectory(output);
    using (var form = new ClaudeStatsForm(true))
    {
        form.UpdateSnapshot(claude); form.CreateControl();
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(0, 0, image.Width, image.Height));
        image.Save(Path.Combine(output, "claude-overlay.png"), ImageFormat.Png);
    }
    using (var form = new CodexStatsForm(true))
    {
        form.UpdateSnapshot(codex); form.CreateControl();
        using var image = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(image, new Rectangle(0, 0, image.Width, image.Height));
        image.Save(Path.Combine(output, "codex-overlay.png"), ImageFormat.Png);
    }
    using var icons = new Bitmap(148, 72);
    using Graphics g = Graphics.FromImage(icons);
    g.Clear(Color.FromArgb(245, 246, 248));
    g.InterpolationMode = InterpolationMode.NearestNeighbor;
    using Icon claudeIcon = TrayIconRenderer.Create(42, ProviderState.Ready, UsageProvider.Claude);
    using Icon codexIcon = TrayIconRenderer.Create(13, ProviderState.Ready, UsageProvider.Codex);
    using Bitmap claudeBitmap = claudeIcon.ToBitmap();
    using Bitmap codexBitmap = codexIcon.ToBitmap();
    g.DrawImage(claudeBitmap, new Rectangle(4, 4, 64, 64));
    g.DrawImage(codexBitmap, new Rectangle(80, 4, 64, 64));
    icons.Save(Path.Combine(output, "tray-icons.png"), ImageFormat.Png);

    using (var social = new Bitmap(1280, 640))
    using (Graphics socialGraphics = Graphics.FromImage(social))
    {
        socialGraphics.SmoothingMode = SmoothingMode.AntiAlias;
        socialGraphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        socialGraphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        socialGraphics.Clear(Color.FromArgb(25, 28, 36));

        using var claudeAccent = new SolidBrush(TrayIconRenderer.NormalAccentColor(UsageProvider.Claude));
        using var codexAccent = new SolidBrush(TrayIconRenderer.NormalAccentColor(UsageProvider.Codex));
        using var white = new SolidBrush(Color.FromArgb(245, 247, 250));
        using var muted = new SolidBrush(Color.FromArgb(185, 193, 204));
        using var titleFont = new Font("Segoe UI", 52, FontStyle.Bold, GraphicsUnit.Pixel);
        using var subtitleFont = new Font("Segoe UI", 25, FontStyle.Regular, GraphicsUnit.Pixel);
        using var detailFont = new Font("Segoe UI", 19, FontStyle.Regular, GraphicsUnit.Pixel);
        socialGraphics.FillRectangle(claudeAccent, 0, 0, 640, 12);
        socialGraphics.FillRectangle(codexAccent, 640, 0, 640, 12);
        socialGraphics.DrawString("AI Usage Tray", titleFont, white, 68, 52);
        socialGraphics.DrawString("Claude + Codex usage — right beside the Windows clock", subtitleFont, white, 70, 126);
        socialGraphics.DrawString("Windows 11   •   Local-only   •   No API key", detailFont, muted, 71, 172);
        socialGraphics.DrawString("@tarailab", detailFont, muted, 1066, 64);

        socialGraphics.DrawImage(claudeBitmap, new Rectangle(70, 230, 104, 104));
        socialGraphics.DrawImage(codexBitmap, new Rectangle(190, 230, 104, 104));
        using var claudeOverlay = new Bitmap(Path.Combine(output, "claude-overlay.png"));
        using var codexOverlay = new Bitmap(Path.Combine(output, "codex-overlay.png"));
        socialGraphics.DrawImage(claudeOverlay, new Rectangle(335, 220, 450, 368));
        socialGraphics.DrawImage(codexOverlay, new Rectangle(805, 280, 405, 308));
        social.Save(Path.Combine(output, "social-preview.png"), ImageFormat.Png);
    }

    using var brand = new Bitmap(64, 64);
    using (Graphics brandGraphics = Graphics.FromImage(brand))
    {
        brandGraphics.SmoothingMode = SmoothingMode.AntiAlias;
        brandGraphics.Clear(Color.FromArgb(25, 28, 36));
        using var claudeBrand = new Pen(TrayIconRenderer.NormalAccentColor(UsageProvider.Claude), 5);
        using var codexBrand = new Pen(TrayIconRenderer.NormalAccentColor(UsageProvider.Codex), 5);
        brandGraphics.DrawLines(claudeBrand, new Point[] { new(3, 60), new(3, 3), new(32, 3) });
        brandGraphics.DrawLines(codexBrand, new Point[] { new(32, 3), new(60, 3), new(60, 60), new(32, 60) });
        using var font = new Font("Arial Narrow", 27, FontStyle.Bold, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.White);
        string label = "AI";
        SizeF labelSize = brandGraphics.MeasureString(label, font);
        brandGraphics.DrawString(label, font, brush, (64 - labelSize.Width) / 2f, (64 - labelSize.Height) / 2f - 2);
    }
    IntPtr iconHandle = brand.GetHicon();
    try
    {
        using Icon temporary = Icon.FromHandle(iconHandle);
        using Icon applicationIcon = (Icon)temporary.Clone();
        using var stream = File.Create(Path.Combine(repository, "src", "AIUsageTray", "AIUsageTray.ico"));
        applicationIcon.Save(stream);
    }
    finally { NativeMethods.DestroyIcon(iconHandle); }
    Console.WriteLine($"RENDER: {output}");
}

internal static class NativeMethods
{
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyIcon(IntPtr handle);
}
