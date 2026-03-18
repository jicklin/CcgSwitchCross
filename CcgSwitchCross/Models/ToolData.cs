using System.Text.Json.Serialization;

namespace CcgSwitchCross.Models;

public class ToolData
{
    [JsonPropertyName("tool")]
    public AgentTool Tool { get; set; }

    [JsonPropertyName("configs")]
    public List<ApiConfig> Configs { get; set; } = new();

    [JsonPropertyName("activeConfigId")]
    public Guid? ActiveConfigId { get; set; }

    [JsonPropertyName("switchHistory")]
    public List<SwitchRecord> SwitchHistory { get; set; } = new();

    [JsonIgnore]
    public ApiConfig? ActiveConfig => Configs.FirstOrDefault(c => c.Id == ActiveConfigId);
}
