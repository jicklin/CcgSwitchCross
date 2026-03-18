using Avalonia.Media;

namespace CcgSwitchCross.Models;

public enum AgentTool
{
    ClaudeCode,
    GeminiCLI,
    Codex,
    OpenCode,
    DroidCLI
}

public static class AgentToolExtensions
{
    public static readonly AgentTool[] AllTools =
    {
        AgentTool.ClaudeCode,
        AgentTool.GeminiCLI,
        AgentTool.Codex,
        AgentTool.OpenCode,
        AgentTool.DroidCLI
    };

    public static string GetDisplayName(this AgentTool tool) => tool switch
    {
        AgentTool.ClaudeCode => "Claude Code",
        AgentTool.GeminiCLI => "Gemini CLI",
        AgentTool.Codex => "Codex",
        AgentTool.OpenCode => "OpenCode",
        AgentTool.DroidCLI => "Droid CLI",
        _ => tool.ToString()
    };

    public static AgentTool? FromDisplayName(string name) => name switch
    {
        "Claude Code" => AgentTool.ClaudeCode,
        "Gemini CLI" => AgentTool.GeminiCLI,
        "Codex" => AgentTool.Codex,
        "OpenCode" => AgentTool.OpenCode,
        "Droid CLI" => AgentTool.DroidCLI,
        _ => null
    };

    public static string GetIconUri(this AgentTool tool) => tool switch
    {
        AgentTool.ClaudeCode => "avares://CcgSwitchCross/Assets/Icons/claude-color.svg",
        AgentTool.GeminiCLI => "avares://CcgSwitchCross/Assets/Icons/gemini-color.svg",
        AgentTool.Codex => "avares://CcgSwitchCross/Assets/Icons/codex-color.svg",
        AgentTool.OpenCode => "avares://CcgSwitchCross/Assets/Icons/opencode-color.svg",
        AgentTool.DroidCLI => "avares://CcgSwitchCross/Assets/Icons/droid-color.svg",
        _ => ""
    };

    public static Color GetBrandColor(this AgentTool tool) => tool switch
    {
        AgentTool.ClaudeCode => Color.Parse("#E67E22"),
        AgentTool.GeminiCLI => Color.Parse("#4285F4"),
        AgentTool.Codex => Color.Parse("#10A37F"),
        AgentTool.OpenCode => Color.Parse("#6366F1"),
        AgentTool.DroidCLI => Color.Parse("#EC4899"),
        _ => Colors.Gray
    };

    public static string GetConfigFileDescription(this AgentTool tool, bool isWindows = false) => tool switch
    {
        AgentTool.ClaudeCode => isWindows
            ? "%USERPROFILE%\\.claude\\settings.json"
            : "~/.claude/settings.json",
        AgentTool.GeminiCLI => isWindows
            ? "%USERPROFILE%\\.gemini\\.env + settings.json"
            : "~/.gemini/.env + settings.json",
        AgentTool.Codex => isWindows
            ? "%USERPROFILE%\\.codex\\auth.json + config.toml"
            : "~/.codex/auth.json + config.toml",
        AgentTool.OpenCode => isWindows
            ? "%USERPROFILE%\\.config\\opencode\\opencode.json"
            : "~/.config/opencode/opencode.json",
        AgentTool.DroidCLI => isWindows
            ? "%USERPROFILE%\\.factory\\config.json"
            : "~/.factory/config.json",
        _ => ""
    };

    public static string[] GetModelKeywords(this AgentTool tool) => tool switch
    {
        AgentTool.ClaudeCode => new[] { "claude", "anthropic" },
        AgentTool.GeminiCLI => new[] { "gemini", "google" },
        AgentTool.Codex => new[] { "gpt", "o1", "o3", "o4", "codex", "chatgpt", "dall-e", "whisper", "tts", "text-embedding" },
        AgentTool.OpenCode => new[] { "claude", "anthropic", "gpt", "o1", "o3", "o4", "gemini", "google" },
        AgentTool.DroidCLI => new[] { "claude", "anthropic", "gpt", "o1", "o3", "o4" },
        _ => Array.Empty<string>()
    };

    public static bool MatchesModel(this AgentTool tool, string modelId)
    {
        var lowered = modelId.ToLowerInvariant();
        return tool.GetModelKeywords().Any(k => lowered.Contains(k));
    }
}
