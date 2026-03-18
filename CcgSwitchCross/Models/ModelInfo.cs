using System.Text.Json.Serialization;

namespace CcgSwitchCross.Models;

public class ModelInfo
{
    public string Id { get; set; } = "";
    public string? OwnedBy { get; set; }
    public DateTime? Created { get; set; }
}

public class ModelsResponse
{
    [JsonPropertyName("object")]
    public string? Object { get; set; }

    [JsonPropertyName("data")]
    public List<ModelData> Data { get; set; } = new();

    public class ModelData
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("owned_by")]
        public string? OwnedBy { get; set; }

        [JsonPropertyName("created")]
        public long? Created { get; set; }
    }
}
