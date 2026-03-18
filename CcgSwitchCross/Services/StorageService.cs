using System.Text.Json;
using CcgSwitchCross.Models;

namespace CcgSwitchCross.Services;

public class StorageService
{
    private readonly PlatformPaths _paths;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new AppDataJsonConverter(), new AgentToolJsonConverter() }
    };

    public StorageService(PlatformPaths paths)
    {
        _paths = paths;
    }

    public AppData Load()
    {
        try
        {
            if (!File.Exists(_paths.AppDataFile))
                return new AppData();

            var json = File.ReadAllText(_paths.AppDataFile);
            var data = JsonSerializer.Deserialize<AppData>(json, Options);
            if (data == null)
                return new AppData();

            // Ensure all tools have entries
            foreach (var tool in AgentToolExtensions.AllTools)
            {
                if (!data.Tools.ContainsKey(tool))
                    data.Tools[tool] = new ToolData { Tool = tool };
            }

            return data;
        }
        catch
        {
            return new AppData();
        }
    }

    public void Save(AppData data)
    {
        try
        {
            var dir = Path.GetDirectoryName(_paths.AppDataFile)!;
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(data, Options);
            var tmpFile = _paths.AppDataFile + ".tmp";
            File.WriteAllText(tmpFile, json);
            File.Move(tmpFile, _paths.AppDataFile, overwrite: true);
        }
        catch
        {
            // Silently fail for now
        }
    }
}
