using System.Runtime.InteropServices;

namespace CcgSwitchCross.Services;

public class PlatformPaths
{
    public bool IsWindows { get; } = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
    public bool IsMacOS { get; } = RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

    public string HomeDir { get; } = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public string AppDataDir
    {
        get
        {
            if (IsWindows)
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CcgSwitch");
            if (IsMacOS)
                return Path.Combine(HomeDir, "Library", "Application Support", "CcgSwitch");
            // Linux
            return Path.Combine(HomeDir, ".config", "CcgSwitch");
        }
    }

    public string AppDataFile => Path.Combine(AppDataDir, "app_data.json");

    // Claude Code
    public string ClaudeSettingsPath => Path.Combine(HomeDir, ".claude", "settings.json");

    // Gemini CLI
    public string GeminiDir => Path.Combine(HomeDir, ".gemini");
    public string GeminiEnvPath => Path.Combine(GeminiDir, ".env");
    public string GeminiSettingsPath => Path.Combine(GeminiDir, "settings.json");

    // Codex
    public string CodexDir => Path.Combine(HomeDir, ".codex");
    public string CodexAuthPath => Path.Combine(CodexDir, "auth.json");
    public string CodexConfigPath => Path.Combine(CodexDir, "config.toml");

    // OpenCode
    public string OpenCodeConfigPath => Path.Combine(HomeDir, ".config", "opencode", "opencode.json");

    // Droid CLI
    public string DroidConfigPath => Path.Combine(HomeDir, ".factory", "config.json");
}
