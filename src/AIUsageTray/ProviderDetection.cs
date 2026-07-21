namespace AIUsageTray;

internal sealed record ClaudeInstallationEvidence(bool Desktop, bool Code);

internal sealed record CodexLocation(string Home, string SessionsRoot, bool IsCustom);

internal static class ProviderDetection
{
    internal static ClaudeInstallationEvidence DetectClaude()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        bool desktop = Directory.Exists(Path.Combine(roaming, "Claude")) ||
                       DirectoryExistsWithPattern(Path.Combine(local, "Packages"), "Claude_*") ||
                       File.Exists(Path.Combine(local, "Programs", "Claude", "Claude.exe"));
        string? configuredCodeHome = FirstEnvironmentValue("CLAUDE_CONFIG_DIR");
        bool code = Directory.Exists(configuredCodeHome ?? Path.Combine(profile, ".claude")) ||
                    ExecutableExistsOnPath("claude.exe", "claude.cmd");
        return new(desktop, code);
    }

    internal static CodexLocation ResolveCodexLocation()
    {
        string? configured = FirstEnvironmentValue("CODEX_HOME");
        string profile = Environment.GetEnvironmentVariable("USERPROFILE")
            ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return ResolveCodexLocationFromValues(configured, profile);
    }

    internal static CodexLocation ResolveCodexLocationFromValues(string? configuredHome, string userProfile)
    {
        bool custom = !string.IsNullOrWhiteSpace(configuredHome);
        string raw = custom ? configuredHome! : Path.Combine(userProfile, ".codex");
        string expanded = Environment.ExpandEnvironmentVariables(raw.Trim().Trim('"'));
        string home = Path.GetFullPath(expanded);
        return new(home, Path.Combine(home, "sessions"), custom);
    }

    internal static bool DetectCodex(CodexLocation location)
    {
        if (Directory.Exists(location.Home)) return true;
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return DirectoryExistsWithPattern(Path.Combine(local, "Packages"), "OpenAI.Codex_*") ||
               File.Exists(Path.Combine(local, "Programs", "OpenAI", "Codex", "codex.exe")) ||
               ExecutableExistsOnPath("codex.exe", "codex.cmd");
    }

    private static string? FirstEnvironmentValue(string name)
    {
        foreach (EnvironmentVariableTarget target in new[]
                 { EnvironmentVariableTarget.Process, EnvironmentVariableTarget.User, EnvironmentVariableTarget.Machine })
        {
            try
            {
                string? value = Environment.GetEnvironmentVariable(name, target);
                if (!string.IsNullOrWhiteSpace(value)) return value;
            }
            catch (System.Security.SecurityException) { }
            catch (UnauthorizedAccessException) { }
        }
        return null;
    }

    private static bool DirectoryExistsWithPattern(string parent, string pattern)
    {
        if (!Directory.Exists(parent)) return false;
        try { return Directory.EnumerateDirectories(parent, pattern, SearchOption.TopDirectoryOnly).Any(); }
        catch (UnauthorizedAccessException) { return false; }
        catch (IOException) { return false; }
    }

    private static bool ExecutableExistsOnPath(params string[] names)
    {
        string? path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path)) return false;
        foreach (string segment in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            string directory = segment.Trim().Trim('"');
            foreach (string name in names)
                try { if (File.Exists(Path.Combine(directory, name))) return true; }
                catch (ArgumentException) { }
                catch (NotSupportedException) { }
        }
        return false;
    }
}
