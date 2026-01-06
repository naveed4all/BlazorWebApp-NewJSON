using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlazorWebApp.Models.JsonSchema
{
    public class SchemaProperty
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("default")]
        [JsonConverter(typeof(JsonConverter))]
        public object? Default { get; set; }

        [JsonPropertyName("enum")]
        public List<object>? Enum { get; set; }

        [JsonPropertyName("minLength")]
        public int? MinLength { get; set; }

        [JsonPropertyName("maxLength")]
        public int? MaxLength { get; set; }

        [JsonPropertyName("pattern")]
        public string? Pattern { get; set; }

        [JsonPropertyName("minimum")]
        public decimal? Minimum { get; set; }

        [JsonPropertyName("maximum")]
        public decimal? Maximum { get; set; }

        [JsonPropertyName("format")]
        public string? Format { get; set; }

        [JsonPropertyName("items")]
        public SchemaProperty? Items { get; set; }

        [JsonPropertyName("properties")]
        public Dictionary<string, SchemaProperty>? Properties { get; set; }

        [JsonPropertyName("required")]
        public List<string>? Required { get; set; }

        [JsonPropertyName("dependentSchemas")]
        public Dictionary<string, SchemaProperty>? DependentSchemas { get; set; }

        [JsonPropertyName("oneOf")]
        public List<SchemaProperty>? OneOf { get; set; }

        [JsonPropertyName("allOf")]
        public List<SchemaProperty>? AllOf { get; set; }

        [JsonPropertyName("additionalProperties")]
        public bool? AdditionalProperties { get; set; }

        [JsonPropertyName("exclusiveMinimum")]
        public decimal? ExclusiveMinimum { get; set; }

        [JsonPropertyName("exclusiveMaximum")]
        public decimal? ExclusiveMaximum { get; set; }

        [JsonPropertyName("examples")]
        public List<object>? Examples { get; set; }

        [JsonPropertyName("version")]
        public string? Version { get; set; }

        [JsonPropertyName("$comment")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Comment { get; set; }

        public bool IsValidType() =>
            JsonSchemaTypeConstants.IsValidType(Type);

        public bool IsValidFormat() =>
            JsonSchemaFormatConstants.IsValidFormat(Format);

        public bool IsRequired(string fieldName) => Required?.Contains(fieldName) ?? false;

        public class JsonConverter : System.Text.Json.Serialization.JsonConverter<object>
        {
            public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                return reader.TokenType switch
                {
                    System.Text.Json.JsonTokenType.True => true,
                    System.Text.Json.JsonTokenType.False => false,
                    System.Text.Json.JsonTokenType.Number => reader.GetDecimal(),
                    System.Text.Json.JsonTokenType.String => reader.GetString(),
                    System.Text.Json.JsonTokenType.Null => null,
                    _ => System.Text.Json.JsonDocument.ParseValue(ref reader).RootElement
                };
            }

            public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
            {
                System.Text.Json.JsonSerializer.Serialize(writer, value, value?.GetType() ?? typeof(object), options);
            }
        }
    }



    //public class SchemaProperty
    //{
    //    [JsonPropertyName("type")]
    //    public string? Type { get; set; }

    //    [JsonPropertyName("title")]
    //    public string? Title { get; set; }

    //    [JsonPropertyName("description")]
    //    public string? Description { get; set; }

    //    [JsonPropertyName("default")]
    //    [JsonConverter(typeof(JsonConverter))]
    //    public object? Default { get; set; }

    //    [JsonPropertyName("enum")]
    //    public List<object>? Enum { get; set; }

    //    [JsonPropertyName("minLength")]
    //    public int? MinLength { get; set; }

    //    [JsonPropertyName("maxLength")]
    //    public int? MaxLength { get; set; }

    //    [JsonPropertyName("pattern")]
    //    public string? Pattern { get; set; }

    //    [JsonPropertyName("minimum")]
    //    public decimal? Minimum { get; set; }

    //    [JsonPropertyName("maximum")]
    //    public decimal? Maximum { get; set; }

    //    [JsonPropertyName("format")]
    //    public string? Format { get; set; }

    //    [JsonPropertyName("items")]
    //    public SchemaProperty? Items { get; set; }

    //    [JsonPropertyName("properties")]
    //    public Dictionary<string, SchemaProperty>? Properties { get; set; }

    //    [JsonPropertyName("required")]
    //    public List<string>? Required { get; set; }

    //    [JsonPropertyName("dependentSchemas")]
    //    public Dictionary<string, SchemaProperty>? DependentSchemas { get; set; }

    //    [JsonPropertyName("oneOf")]
    //    public List<SchemaProperty>? OneOf { get; set; }

    //    [JsonPropertyName("allOf")]
    //    public List<SchemaProperty>? AllOf { get; set; }

    //    [JsonPropertyName("additionalProperties")]
    //    public bool? AdditionalProperties { get; set; }

    //    [JsonPropertyName("exclusiveMinimum")]
    //    public decimal? ExclusiveMinimum { get; set; }

    //    [JsonPropertyName("exclusiveMaximum")]
    //    public decimal? ExclusiveMaximum { get; set; }

    //    [JsonPropertyName("examples")]
    //    public List<object>? Examples { get; set; }

    //    [JsonPropertyName("version")]
    //    public string? Version { get; set; }

    //    [JsonPropertyName("$comment")]
    //    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    //    public string? Comment { get; set; }

    //    public bool IsRequired(string fieldName) => Required?.Contains(fieldName) ?? false;

    //    public class JsonConverter : System.Text.Json.Serialization.JsonConverter<object>
    //    {
    //        public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    //        {
    //            return reader.TokenType switch
    //            {
    //                System.Text.Json.JsonTokenType.True => true,
    //                System.Text.Json.JsonTokenType.False => false,
    //                System.Text.Json.JsonTokenType.Number => reader.GetDecimal(),
    //                System.Text.Json.JsonTokenType.String => reader.GetString(),
    //                System.Text.Json.JsonTokenType.Null => null,
    //                _ => System.Text.Json.JsonDocument.ParseValue(ref reader).RootElement
    //            };
    //        }

    //        public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
    //        {
    //            System.Text.Json.JsonSerializer.Serialize(writer, value, value?.GetType() ?? typeof(object), options);
    //        }
    //    }
    //}    
}