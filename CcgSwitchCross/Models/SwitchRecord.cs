using System.Text.Json.Serialization;

namespace CcgSwitchCross.Models;

public class SwitchRecord
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [JsonPropertyName("configId")]
    public Guid ConfigId { get; set; }

    [JsonPropertyName("configName")]
    public string ConfigName { get; set; } = "";

    [JsonPropertyName("baseUrl")]
    public string BaseUrl { get; set; } = "";

    [JsonPropertyName("switchedAt")]
    public DateTime SwitchedAt { get; set; } = DateTime.UtcNow;
}
