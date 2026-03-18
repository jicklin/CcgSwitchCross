using System.Text.Json;
using System.Text.Json.Nodes;
using CcgSwitchCross.Models;
using Tomlyn;
using Tomlyn.Model;

namespace CcgSwitchCross.Services;

public class ConfigSyncService
{
    private readonly PlatformPaths _paths;

    public ConfigSyncService(PlatformPaths paths)
    {
        _paths = paths;
    }

    public record struct CurrentConfig(string BaseUrl, string ApiKey);

    // ========== Sync (Write) ==========

    public (bool Success, string Message) SyncConfig(ApiConfig config, AgentTool tool)
    {
        try
        {
            var msg = tool switch
            {
                AgentTool.ClaudeCode => SyncClaudeCode(config),
                AgentTool.GeminiCLI => SyncGeminiCLI(config),
                AgentTool.Codex => SyncCodex(config),
                AgentTool.OpenCode => SyncOpenCode(config),
                AgentTool.DroidCLI => SyncDroid(config),
                _ => throw new ArgumentException($"Unknown tool: {tool}")
            };
            return (true, msg);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private string SyncClaudeCode(ApiConfig config)
    {
        var path = _paths.ClaudeSettingsPath;
        JsonNode root;

        if (File.Exists(path))
        {
            var existing = File.ReadAllText(path);
            root = JsonNode.Parse(existing) ?? new JsonObject();
        }
        else
        {
            root = new JsonObject();
        }

        var env = root["env"]?.AsObject() ?? new JsonObject();
        env["ANTHROPIC_AUTH_TOKEN"] = config.ApiKey;
        env["ANTHROPIC_BASE_URL"] = config.BaseUrl;
        env["CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC"] = "1";
        root["env"] = env;

        EnsureDirectoryExists(path);
        var json = root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
        return $"已更新 {path}";
    }

    private string SyncGeminiCLI(ApiConfig config)
    {
        EnsureDirectoryExists(_paths.GeminiEnvPath);

        // Write .env file
        var envLines = new List<string>();
        if (File.Exists(_paths.GeminiEnvPath))
        {
            var existing = File.ReadAllLines(_paths.GeminiEnvPath).ToList();
            var handled = new HashSet<string>();
            foreach (var line in existing)
            {
                if (line.TrimStart().StartsWith("GOOGLE_GEMINI_BASE_URL="))
                {
                    envLines.Add($"GOOGLE_GEMINI_BASE_URL={config.BaseUrl}");
                    handled.Add("GOOGLE_GEMINI_BASE_URL");
                }
                else if (line.TrimStart().StartsWith("GEMINI_API_KEY="))
                {
                    envLines.Add($"GEMINI_API_KEY={config.ApiKey}");
                    handled.Add("GEMINI_API_KEY");
                }
                else
                {
                    envLines.Add(line);
                }
            }
            if (!handled.Contains("GOOGLE_GEMINI_BASE_URL"))
                envLines.Add($"GOOGLE_GEMINI_BASE_URL={config.BaseUrl}");
            if (!handled.Contains("GEMINI_API_KEY"))
                envLines.Add($"GEMINI_API_KEY={config.ApiKey}");
        }
        else
        {
            envLines.Add($"GOOGLE_GEMINI_BASE_URL={config.BaseUrl}");
            envLines.Add($"GEMINI_API_KEY={config.ApiKey}");
        }
        File.WriteAllLines(_paths.GeminiEnvPath, envLines);

        // Write settings.json
        var settings = new JsonObject
        {
            ["ide"] = new JsonObject { ["enabled"] = true },
            ["security"] = new JsonObject
            {
                ["auth"] = new JsonObject { ["selectedType"] = "gemini-api-key" }
            }
        };

        if (File.Exists(_paths.GeminiSettingsPath))
        {
            try
            {
                var existing = JsonNode.Parse(File.ReadAllText(_paths.GeminiSettingsPath));
                if (existing != null)
                {
                    // Preserve existing fields, update auth
                    existing["security"] = settings["security"]!.DeepClone();
                    if (existing["ide"] == null)
                        existing["ide"] = settings["ide"]!.DeepClone();
                    settings = existing.AsObject();
                }
            }
            catch { /* Use fresh settings */ }
        }

        File.WriteAllText(_paths.GeminiSettingsPath,
            settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

        return $"已更新 {_paths.GeminiDir}";
    }

    private string SyncCodex(ApiConfig config)
    {
        EnsureDirectoryExists(_paths.CodexAuthPath);

        // 1. auth.json
        var authObj = new JsonObject
        {
            ["OPENAI_API_KEY"] = config.ApiKey
        };
        File.WriteAllText(_paths.CodexAuthPath,
            authObj.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

        // 2. config.toml
        UpdateCodexConfigToml(config);

        return $"已更新 {_paths.CodexDir}";
    }

    private void UpdateCodexConfigToml(ApiConfig config)
    {
        var alias = string.IsNullOrWhiteSpace(config.ProviderAlias) ? "custom" : config.ProviderAlias;
        var baseUrl = NormalizeBaseUrlForCodex(config.BaseUrl);

        TomlTable toml;
        if (File.Exists(_paths.CodexConfigPath))
        {
            try
            {
                var content = File.ReadAllText(_paths.CodexConfigPath);
                toml = Toml.ToModel(content);
            }
            catch
            {
                toml = new TomlTable();
            }
        }
        else
        {
            toml = new TomlTable();
        }

        toml["model_provider"] = alias;

        if (_paths.IsWindows)
            toml["windows_wsl_setup_acknowledged"] = true;

        // Ensure model_providers table exists
        if (!toml.ContainsKey("model_providers") || toml["model_providers"] is not TomlTable)
            toml["model_providers"] = new TomlTable();

        var providers = (TomlTable)toml["model_providers"];
        var section = new TomlTable
        {
            ["name"] = alias,
            ["base_url"] = baseUrl,
            ["wire_api"] = "responses",
            ["requires_openai_auth"] = true
        };
        providers[alias] = section;

        File.WriteAllText(_paths.CodexConfigPath, Toml.FromModel(toml));
    }

    private string SyncOpenCode(ApiConfig config)
    {
        EnsureDirectoryExists(_paths.OpenCodeConfigPath);

        JsonNode root;
        if (File.Exists(_paths.OpenCodeConfigPath))
        {
            try
            {
                root = JsonNode.Parse(File.ReadAllText(_paths.OpenCodeConfigPath)) ?? new JsonObject();
            }
            catch
            {
                root = new JsonObject();
            }
        }
        else
        {
            root = new JsonObject();
        }

        var provider = root["provider"]?.AsObject() ?? new JsonObject();

        // Update all provider entries' baseURL and apiKey
        UpdateOpenCodeProvider(provider, "cchClaude", "@ai-sdk/anthropic", "Claude via cch",
            config.BaseUrl.TrimEnd('/') + "/v1", config.ApiKey);
        UpdateOpenCodeProvider(provider, "cchGPT", "@ai-sdk/openai", "GPT via cch",
            config.BaseUrl.TrimEnd('/') + "/v1", config.ApiKey);
        UpdateOpenCodeProvider(provider, "cchGemini", "@ai-sdk/google", "Gemini via cch",
            config.BaseUrl.TrimEnd('/') + "/v1beta", config.ApiKey);

        root["provider"] = provider;

        File.WriteAllText(_paths.OpenCodeConfigPath,
            root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return $"已更新 {_paths.OpenCodeConfigPath}";
    }

    private static void UpdateOpenCodeProvider(JsonObject provider, string key, string npm, string name,
        string baseUrl, string apiKey)
    {
        var entry = provider[key]?.AsObject();
        if (entry == null)
        {
            entry = new JsonObject { ["npm"] = npm, ["name"] = name };
            provider[key] = entry;
        }

        var options = entry["options"]?.AsObject() ?? new JsonObject();
        options["baseURL"] = baseUrl;
        options["apiKey"] = apiKey;
        entry["options"] = options;

        // Ensure models section exists (preserve if already there)
        if (entry["models"] == null)
            entry["models"] = new JsonObject();
    }

    private string SyncDroid(ApiConfig config)
    {
        EnsureDirectoryExists(_paths.DroidConfigPath);

        JsonNode root;
        if (File.Exists(_paths.DroidConfigPath))
        {
            try
            {
                root = JsonNode.Parse(File.ReadAllText(_paths.DroidConfigPath)) ?? new JsonObject();
            }
            catch
            {
                root = new JsonObject();
            }
        }
        else
        {
            root = new JsonObject();
        }

        var baseUrlClean = config.BaseUrl.TrimEnd('/');
        var customModels = new JsonArray
        {
            new JsonObject
            {
                ["model_display_name"] = "Sonnet 4.5 [cch]",
                ["model"] = "claude-sonnet-4-5-20250929",
                ["base_url"] = baseUrlClean,
                ["api_key"] = config.ApiKey,
                ["provider"] = "anthropic"
            },
            new JsonObject
            {
                ["model_display_name"] = "GPT-5.2 [cch]",
                ["model"] = "gpt-5.2",
                ["base_url"] = baseUrlClean + "/v1",
                ["api_key"] = config.ApiKey,
                ["provider"] = "openai"
            }
        };

        root["custom_models"] = customModels;

        File.WriteAllText(_paths.DroidConfigPath,
            root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        return $"已更新 {_paths.DroidConfigPath}";
    }

    // ========== Read Current Config ==========

    public CurrentConfig? ReadCurrentConfig(AgentTool tool) => tool switch
    {
        AgentTool.ClaudeCode => ReadClaudeCodeConfig(),
        AgentTool.GeminiCLI => ReadGeminiConfig(),
        AgentTool.Codex => ReadCodexConfig(),
        AgentTool.OpenCode => ReadOpenCodeConfig(),
        AgentTool.DroidCLI => ReadDroidConfig(),
        _ => null
    };

    private CurrentConfig? ReadClaudeCodeConfig()
    {
        if (!File.Exists(_paths.ClaudeSettingsPath)) return null;
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(_paths.ClaudeSettingsPath));
            var env = root?["env"];
            if (env == null) return null;
            var baseUrl = env["ANTHROPIC_BASE_URL"]?.GetValue<string>() ?? "";
            var apiKey = env["ANTHROPIC_AUTH_TOKEN"]?.GetValue<string>() ?? "";
            if (string.IsNullOrEmpty(baseUrl) && string.IsNullOrEmpty(apiKey)) return null;
            return new CurrentConfig(baseUrl, apiKey);
        }
        catch { return null; }
    }

    private CurrentConfig? ReadGeminiConfig()
    {
        if (!File.Exists(_paths.GeminiEnvPath)) return null;
        try
        {
            var lines = File.ReadAllLines(_paths.GeminiEnvPath);
            string baseUrl = "", apiKey = "";
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("GEMINI_API_KEY="))
                    apiKey = trimmed["GEMINI_API_KEY=".Length..];
                else if (trimmed.StartsWith("GOOGLE_GEMINI_BASE_URL="))
                    baseUrl = trimmed["GOOGLE_GEMINI_BASE_URL=".Length..];
            }
            if (string.IsNullOrEmpty(baseUrl) && string.IsNullOrEmpty(apiKey)) return null;
            return new CurrentConfig(baseUrl, apiKey);
        }
        catch { return null; }
    }

    private CurrentConfig? ReadCodexConfig()
    {
        string apiKey = "", baseUrl = "";
        try
        {
            if (File.Exists(_paths.CodexAuthPath))
            {
                var root = JsonNode.Parse(File.ReadAllText(_paths.CodexAuthPath));
                apiKey = root?["OPENAI_API_KEY"]?.GetValue<string>() ?? "";
            }
        }
        catch { /* ignore */ }

        try
        {
            if (File.Exists(_paths.CodexConfigPath))
            {
                var content = File.ReadAllText(_paths.CodexConfigPath);
                var toml = Toml.ToModel(content);
                // Find first base_url in model_providers
                if (toml.TryGetValue("model_providers", out var mp) && mp is TomlTable providers)
                {
                    foreach (var kvp in providers)
                    {
                        if (kvp.Value is TomlTable section && section.TryGetValue("base_url", out var bu))
                        {
                            baseUrl = bu?.ToString() ?? "";
                            break;
                        }
                    }
                }
            }
        }
        catch { /* ignore */ }

        if (string.IsNullOrEmpty(apiKey) && string.IsNullOrEmpty(baseUrl)) return null;
        return new CurrentConfig(baseUrl, apiKey);
    }

    private CurrentConfig? ReadOpenCodeConfig()
    {
        if (!File.Exists(_paths.OpenCodeConfigPath)) return null;
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(_paths.OpenCodeConfigPath));
            var provider = root?["provider"];
            if (provider == null) return null;

            // Read from first provider entry
            foreach (var prop in provider.AsObject())
            {
                var options = prop.Value?["options"];
                if (options == null) continue;
                var baseUrl = options["baseURL"]?.GetValue<string>() ?? "";
                var apiKey = options["apiKey"]?.GetValue<string>() ?? "";
                if (!string.IsNullOrEmpty(baseUrl) || !string.IsNullOrEmpty(apiKey))
                    return new CurrentConfig(baseUrl, apiKey);
            }
            return null;
        }
        catch { return null; }
    }

    private CurrentConfig? ReadDroidConfig()
    {
        if (!File.Exists(_paths.DroidConfigPath)) return null;
        try
        {
            var root = JsonNode.Parse(File.ReadAllText(_paths.DroidConfigPath));
            var models = root?["custom_models"]?.AsArray();
            if (models == null || models.Count == 0) return null;
            var first = models[0];
            var baseUrl = first?["base_url"]?.GetValue<string>() ?? "";
            var apiKey = first?["api_key"]?.GetValue<string>() ?? "";
            if (string.IsNullOrEmpty(baseUrl) && string.IsNullOrEmpty(apiKey)) return null;
            return new CurrentConfig(baseUrl, apiKey);
        }
        catch { return null; }
    }

    // Read Codex provider alias from config.toml
    public string ReadCodexProviderAlias()
    {
        try
        {
            if (!File.Exists(_paths.CodexConfigPath)) return "custom";
            var content = File.ReadAllText(_paths.CodexConfigPath);
            var toml = Toml.ToModel(content);
            if (toml.TryGetValue("model_provider", out var mp))
                return mp?.ToString() ?? "custom";
            return "custom";
        }
        catch { return "custom"; }
    }

    // ========== Helpers ==========

    private static string NormalizeBaseUrlForCodex(string url)
    {
        var u = url.Trim();
        while (u.EndsWith('/'))
            u = u[..^1];
        if (!u.EndsWith("/v1"))
            u += "/v1";
        return u;
    }

    private static void EnsureDirectoryExists(string filePath)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }
}
