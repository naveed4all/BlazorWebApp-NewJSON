using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using BlazorAuthJsonApp.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using NJsonSchema;
using NJsonSchema.CodeGeneration.CSharp;

namespace BlazorAuthJsonApp.Services
{
    public interface IJsonSchemaService
    {
        Task<JsonSchema> LoadSchemaAsync(string schemaPath);
        Task<JsonSchema> LoadSchemaFromStringAsync(string schemaJson);
        Task<List<FormFieldDefinition>> ParseSchemaToFormFieldsAsync(JsonSchema schema);
        Task<string> GenerateCSharpDtoAsync(JsonSchema schema, string className);
        Task<Type> GenerateDynamicTypeAsync(JsonSchema schema, string typeName);
        Task<bool> ValidateJsonAgainstSchemaAsync(string json, JsonSchema schema);
        Dictionary<string, object> CreateDynamicObjectFromSchema(JsonSchema schema);
    }

    public class JsonSchemaService : IJsonSchemaService
    {
        private readonly IMemoryCache _cache;
        private readonly ILogger<JsonSchemaService> _logger;
        private readonly HttpClient _httpClient;

        public JsonSchemaService(
            IMemoryCache cache,
            ILogger<JsonSchemaService> logger,
            HttpClient httpClient)
        {
            _cache = cache;
            _logger = logger;
            _httpClient = httpClient;
        }

        public async Task<JsonSchema> LoadSchemaAsync(string schemaPath)
        {
            var cacheKey = $"schema_{schemaPath}";

            if (_cache.TryGetValue(cacheKey, out JsonSchema cachedSchema))
            {
                return cachedSchema;
            }

            try
            {
                JsonSchema schema;

                if (schemaPath.StartsWith("http"))
                {
                    var schemaJson = await _httpClient.GetStringAsync(schemaPath);
                    schema = await JsonSchema.FromJsonAsync(schemaJson);
                }
                else
                {
                    schema = await JsonSchema.FromFileAsync(schemaPath);
                }

                _cache.Set(cacheKey, schema, TimeSpan.FromHours(1));
                return schema;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load schema from {Path}", schemaPath);
                throw;
            }
        }

        public async Task<JsonSchema> LoadSchemaFromStringAsync(string schemaJson)
        {
            try
            {
                return await JsonSchema.FromJsonAsync(schemaJson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to parse schema JSON");
                throw;
            }
        }

        public async Task<List<FormFieldDefinition>> ParseSchemaToFormFieldsAsync(JsonSchema schema)
        {
            var fields = new List<FormFieldDefinition>();

            try
            {
                await ParseSchemaProperties(schema, fields, string.Empty);
                return fields;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to parse schema to form fields");
                throw;
            }
        }

        private async Task ParseSchemaProperties(
            JsonSchema schema,
            List<FormFieldDefinition> fields,
            string parentPath)
        {
            if (schema.Properties == null) return;

            foreach (var property in schema.Properties)
            {
                var fieldPath = string.IsNullOrEmpty(parentPath)
                    ? property.Key
                    : $"{parentPath}.{property.Key}";

                var field = new FormFieldDefinition
                {
                    Name = property.Key,
                    Path = fieldPath,
                    Title = property.Value.Title ?? ToTitleCase(property.Key),
                    Description = property.Value.Description,
                    Type = MapJsonSchemaType(property.Value),
                    IsRequired = schema.RequiredProperties?.Contains(property.Key) ?? false,
                    MinLength = property.Value.MinLength,
                    MaxLength = property.Value.MaxLength,
                    Minimum = property.Value.Minimum,
                    Maximum = property.Value.Maximum,
                    Pattern = property.Value.Pattern,
                    Format = property.Value.Format,
                    Enum = property.Value.Enumeration?.Select(e => e.ToString()).ToList(),
                    DefaultValue = property.Value.Default,
                    IsReadOnly = property.Value.IsReadOnly,
                    WriteOnly = property.Value.ExtensionData?.ContainsKey("writeOnly") == true
                };

                // Handle nested objects
                if (property.Value.Type == JsonObjectType.Object && property.Value.Properties?.Any() == true)
                {
                    field.Type = FormFieldType.Object;
                    field.NestedFields = new List<FormFieldDefinition>();
                    await ParseSchemaProperties(property.Value, field.NestedFields, fieldPath);
                }

                fields.Add(field);
            }
        }

        private FormFieldType MapJsonSchemaType(JsonSchemaProperty property)
        {
            // Check format first for specific types
            if (!string.IsNullOrEmpty(property.Format))
            {
                return property.Format.ToLower() switch
                {
                    "email" => FormFieldType.Email,
                    "uri" or "url" => FormFieldType.Url,
                    "date" => FormFieldType.Date,
                    "date-time" => FormFieldType.DateTime,
                    "time" => FormFieldType.Time,
                    "password" => FormFieldType.Password,
                    "uuid" or "guid" => FormFieldType.Guid,
                    "phone" => FormFieldType.Phone,
                    _ => MapByJsonType(property.Type)
                };
            }

            // Check for writeOnly (typically password fields)
            if (property.ExtensionData?.ContainsKey("writeOnly") == true)
            {
                return FormFieldType.Password;
            }

            return MapByJsonType(property.Type);
        }

        private FormFieldType MapByJsonType(JsonObjectType jsonType)
        {
            return jsonType switch
            {
                JsonObjectType.String => FormFieldType.Text,
                JsonObjectType.Integer => FormFieldType.Integer,
                JsonObjectType.Number => FormFieldType.Number,
                JsonObjectType.Boolean => FormFieldType.Checkbox,
                JsonObjectType.Object => FormFieldType.Object,
                JsonObjectType.Array => FormFieldType.Array,
                _ => FormFieldType.Text
            };
        }

        public async Task<string> GenerateCSharpDtoAsync(JsonSchema schema, string className)
        {
            try
            {
                var settings = new CSharpGeneratorSettings
                {
                    Namespace = "BlazorJsonSchemaAuth.Models.Generated",
                    ClassStyle = CSharpClassStyle.Poco,
                    GenerateDataAnnotations = true,
                    GenerateJsonMethods = false,
                    RequiredPropertiesMustBeDefined = true,
                    DateType = "DateTime",
                    DateTimeType = "DateTime"
                };

                var generator = new CSharpGenerator(schema, settings);
                var code = generator.GenerateFile(className);

                _logger.LogInformation("Generated C# DTO for class: {ClassName}", className);
                return code;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate C# DTO");
                throw;
            }
        }

        public async Task<Type> GenerateDynamicTypeAsync(JsonSchema schema, string typeName)
        {
            // This would require runtime compilation with Roslyn
            // For production, pre-generate types or use ExpandoObject
            throw new NotImplementedException("Use ExpandoObject or pre-generated types");
        }

        public async Task<bool> ValidateJsonAgainstSchemaAsync(string json, JsonSchema schema)
        {
            try
            {
                var errors = schema.Validate(json);
                return !errors.Any();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Schema validation failed");
                return false;
            }
        }

        public Dictionary<string, object> CreateDynamicObjectFromSchema(JsonSchema schema)
        {
            var obj = new Dictionary<string, object>();

            foreach (var property in schema.Properties)
            {
                if (property.Value.Type == JsonObjectType.Object && property.Value.Properties?.Any() == true)
                {
                    obj[property.Key] = CreateDynamicObjectFromSchema(property.Value);
                }
                else
                {
                    obj[property.Key] = GetDefaultValue(property.Value);
                }
            }

            return obj;
        }

        private object GetDefaultValue(JsonSchemaProperty property)
        {
            if (property.Default != null) return property.Default;

            return property.Type switch
            {
                JsonObjectType.String => string.Empty,
                JsonObjectType.Integer => 0,
                JsonObjectType.Number => 0.0,
                JsonObjectType.Boolean => false,
                JsonObjectType.Array => new List<object>(),
                JsonObjectType.Object => new Dictionary<string, object>(),
                _ => null
            };
        }

        private string ToTitleCase(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            // Convert camelCase or PascalCase to Title Case
            var result = System.Text.RegularExpressions.Regex.Replace(
                input,
                "([a-z])([A-Z])",
                "$1 $2");

            return char.ToUpper(result[0]) + result.Substring(1);
        }
    }
}
    
    
