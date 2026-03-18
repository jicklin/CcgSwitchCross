using System.Text.Json;
using System.Text.Json.Serialization;

namespace CcgSwitchCross.Models;

public class AppData
{
    public Dictionary<AgentTool, ToolData> Tools { get; set; } = new();

    public AppData()
    {
        foreach (var tool in AgentToolExtensions.AllTools)
        {
            Tools[tool] = new ToolData { Tool = tool };
        }
    }
}

/// <summary>
/// Custom JSON converter to handle Swift's alternating-array dictionary format:
/// { "tools": ["Claude Code", { ... }, "Gemini CLI", { ... }, ...] }
/// </summary>
public class AppDataJsonConverter : JsonConverter<AppData>
{
    private static readonly JsonSerializerOptions ToolDataOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new AgentToolJsonConverter() }
    };

    public override AppData Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var appData = new AppData();

        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Expected StartObject");

        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
                return appData;

            if (reader.TokenType != JsonTokenType.PropertyName)
                throw new JsonException("Expected PropertyName");

            var propName = reader.GetString();
            reader.Read();

            if (propName == "tools")
            {
                if (reader.TokenType != JsonTokenType.StartArray)
                    throw new JsonException("Expected tools to be an array");

                while (reader.Read())
                {
                    if (reader.TokenType == JsonTokenType.EndArray)
                        break;

                    // Read tool display name string
                    if (reader.TokenType != JsonTokenType.String)
                        throw new JsonException("Expected tool name string");

                    var toolName = reader.GetString()!;
                    var tool = AgentToolExtensions.FromDisplayName(toolName);

                    reader.Read(); // Move to ToolData object

                    if (tool.HasValue)
                    {
                        var toolData = JsonSerializer.Deserialize<ToolData>(ref reader, ToolDataOptions);
                        if (toolData != null)
                        {
                            toolData.Tool = tool.Value;
                            appData.Tools[tool.Value] = toolData;
                        }
                    }
                    else
                    {
                        // Skip unknown tool data
                        reader.Skip();
                    }
                }
            }
            else
            {
                reader.Skip();
            }
        }

        return appData;
    }

    public override void Write(Utf8JsonWriter writer, AppData value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WritePropertyName("tools");
        writer.WriteStartArray();

        foreach (var kvp in value.Tools)
        {
            writer.WriteStringValue(kvp.Key.GetDisplayName());
            JsonSerializer.Serialize(writer, kvp.Value, ToolDataOptions);
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
    }
}

/// <summary>
/// Converts AgentTool enum to/from its display name string.
/// </summary>
public class AgentToolJsonConverter : JsonConverter<AgentTool>
{
    public override AgentTool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var name = reader.GetString();
        return AgentToolExtensions.FromDisplayName(name ?? "") ?? AgentTool.ClaudeCode;
    }

    public override void Write(Utf8JsonWriter writer, AgentTool value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.GetDisplayName());
    }
}
