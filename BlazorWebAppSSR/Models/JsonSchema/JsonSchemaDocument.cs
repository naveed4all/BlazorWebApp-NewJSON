using System.Text.Json.Serialization;

namespace BlazorWebApp.Models.JsonSchema
{
    public sealed class JsonSchemaDocument
    {
        public string? Schema { get; set; }           
        public string? Id { get; set; }               
        public string? Title { get; set; }
        public string? Description { get; set; }

        public string Type { get; set; } = "object";

        public List<string> Required { get; set; } = new();

        public Dictionary<string, SchemaProperty> Properties { get; set; } = new();


        [JsonPropertyName("additionalProperties")]
        public bool? AdditionalProperties { get; set; }

        [JsonPropertyName("$comment")]
        public string? Comment { get; set; }
    }
}
