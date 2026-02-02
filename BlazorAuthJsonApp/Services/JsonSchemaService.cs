using BlazorAuthJsonApp.Models;
using BlazorAuthJsonApp.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using NJsonSchema;
using NJsonSchema.CodeGeneration;
using NJsonSchema.CodeGeneration.CSharp;
using System.Text;

namespace BlazorAuthJsonApp.Services
{
    public class JsonSchemaService : IJsonSchemaService
    {
        private readonly IMemoryCache _cache;
        private readonly ILogger<JsonSchemaService> _logger;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;
        private readonly TimeSpan _defaultCacheDuration = TimeSpan.FromHours(1);

        public JsonSchemaService(
            IMemoryCache cache,
            ILogger<JsonSchemaService> logger,
            HttpClient httpClient,
            IConfiguration config)
        {
            _cache = cache;
            _logger = logger;
            _httpClient = httpClient;
            _config = config;
        }

        public async Task<JsonSchema> LoadSchemaAsync(string schemaPath)
        {
            var cacheKey = $"schema_{schemaPath}";

            if (_cache.TryGetValue(cacheKey, out JsonSchema cachedSchema))
            {
                _logger.LogDebug("Returning cached schema: {SchemaPath}", schemaPath);
                return cachedSchema;
            }

            try
            {
                JsonSchema schema;
                var resolvedPath = ResolveSchemaPath(schemaPath);

                if (resolvedPath.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    var schemaJson = await _httpClient.GetStringAsync(resolvedPath);
                    schema = await JsonSchema.FromJsonAsync(schemaJson);
                    _logger.LogInformation("Loaded remote schema: {Url}", resolvedPath);
                }
                else
                {
                    schema = await JsonSchema.FromFileAsync(resolvedPath);
                    _logger.LogInformation("Loaded local schema: {Path}", resolvedPath);
                }

                // Resolve references
                //await schema.ResolveReferencesAsync();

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

        public async Task<List<FormFieldDefinition>> ParseSchemaToFormFieldsAsync(JsonSchema schema, string? path =null)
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
            string parentPath,
            IEnumerable<string>? parentRequiredProperties = null)
        {
            if (schema.Properties == null) return;

            foreach (var property in schema.Properties)
            {
                var fieldPath = string.IsNullOrEmpty(parentPath)
                    ? property.Key
                    : $"{parentPath}.{property.Key}";


                var isRequired = (parentRequiredProperties?.Contains(property.Key) == true) ||
                                 (schema.RequiredProperties?.Contains(property.Key) == true);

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
                    WriteOnly = property.Value.ExtensionData?.ContainsKey("writeOnly") == true,
                    IsArray = property.Value.Type == JsonObjectType.Array,
                    MinItems = property.Value.MinItems,
                    MaxItems = property.Value.MaxItems
                };

                // Handle enum values
                if (property.Value.Enumeration?.Any() == true)
                {
                    field.Enum = property.Value.Enumeration
                        .Select(e => e?.ToString() ?? string.Empty)
                        .Where(e => !string.IsNullOrEmpty(e))
                        .ToList();
                }

                // Handle array items
                if (property.Value.Type == JsonObjectType.Array && property.Value.Item != null)
                {
                    field.IsArray = true;
                    field.ArrayItemType = MapJsonSchemaType(property.Value.Item.Type);

                    // Parse array item schema if it's an object or has properties
                    if (property.Value.Item.Type == JsonObjectType.Object &&
                        property.Value.Item.Properties?.Any() == true)
                    {
                        field.NestedFields = new List<FormFieldDefinition>();

                        // FIX: Convert ICollection<string> to IEnumerable<string>
                        var itemRequired = property.Value.Item.RequiredProperties as IEnumerable<string>
                            ?? property.Value.Item.RequiredProperties?.ToList()
                            ?? Enumerable.Empty<string>();

                        await ParseSchemaProperties(
                            property.Value.Item,
                            field.NestedFields,
                            $"{field.Path}[]", itemRequired);
                    }
                }

                // Handle nested objects
                if (property.Value.Type == JsonObjectType.Object && property.Value.Properties?.Any() == true)
                {
                    field.Type = FormFieldType.Object;
                    field.NestedFields = new List<FormFieldDefinition>();
                    // FIX: Convert ICollection<string> to IEnumerable<string>
                    var objRequired = property.Value.RequiredProperties as IEnumerable<string>
                        ?? property.Value.RequiredProperties?.ToList()
                        ?? Enumerable.Empty<string>();
                    await ParseSchemaProperties(property.Value, field.NestedFields, fieldPath, objRequired);
                }

                // Handle oneOf/anyOf (complex types)
                if (property.Value.OneOf?.Any() == true || property.Value.AnyOf?.Any() == true)
                {
                    field.Type = FormFieldType.Select;
                    field.Enum = GetUnionTypes(property.Value);
                }

                //// Handle nested objects
                //if (property.Value.Type == JsonObjectType.Object && property.Value.Properties?.Any() == true)
                //{
                //    field.Type = FormFieldType.Object;
                //    field.NestedFields = new List<FormFieldDefinition>();
                //    await ParseSchemaProperties(property.Value, field.NestedFields, fieldPath);
                //}

                fields.Add(field);
            }
        }
        private FormFieldType MapJsonSchemaType(JsonObjectType? jsonType)
        {
            if (jsonType == null)
                return FormFieldType.Text;

            // Get the non-nullable value for HasFlag check
            JsonObjectType typeValue = jsonType.Value;

            // Handle combined types (like Object | Array) using bitwise AND
            if ((typeValue & JsonObjectType.Object) == JsonObjectType.Object &&
                (typeValue & JsonObjectType.Array) == JsonObjectType.Array)
            {
                return FormFieldType.Object; // Default to Object for combined types
            }

            // Check individual types using bitwise operations
            if ((typeValue & JsonObjectType.Object) == JsonObjectType.Object)
                return FormFieldType.Object;

            if ((typeValue & JsonObjectType.Array) == JsonObjectType.Array)
                return FormFieldType.Array;

            if ((typeValue & JsonObjectType.Number) == JsonObjectType.Number)
                return FormFieldType.Number;

            if ((typeValue & JsonObjectType.Integer) == JsonObjectType.Integer)
                return FormFieldType.Integer;

            if ((typeValue & JsonObjectType.Boolean) == JsonObjectType.Boolean)
                return FormFieldType.Checkbox;

            if ((typeValue & JsonObjectType.String) == JsonObjectType.String)
                return FormFieldType.Text;

            // If it's None or null, default to String
            return FormFieldType.Text;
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
                    "binary" => FormFieldType.TextArea,
                    _ => MapByJsonType(property.Type)
                };
            }

            // Check for writeOnly (typically password fields)
            if (property.ExtensionData?.ContainsKey("writeOnly") == true)
            {
                return FormFieldType.Password;
            }
            // Check for specific patterns
            if (!string.IsNullOrEmpty(property.Pattern))
            {
                if (property.Pattern.Contains(@"^\+[1-9]\d{1,14}$")) // E.164 phone pattern
                    return FormFieldType.Phone;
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
                JsonObjectType.None => FormFieldType.Text,
                _ => FormFieldType.Text
            };
        }

        private List<string> GetUnionTypes(JsonSchemaProperty property)
        {
            var types = new List<string>();
            var schemas = property.OneOf ?? property.AnyOf;

            if (schemas != null)
            {
                foreach (var schema in schemas)
                {
                    if (schema.Enumeration?.Any() == true)
                    {
                        types.AddRange(schema.Enumeration.Select(e => e?.ToString() ?? string.Empty));
                    }
                    else if (!string.IsNullOrEmpty(schema.Title))
                    {
                        types.Add(schema.Title);
                    }
                }
            }

            return types.Distinct().ToList();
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
                if (errors.Any())
                {
                    foreach (var error in errors)
                    {
                        _logger.LogWarning("Schema validation error: {Error}", error.ToString());
                    }
                }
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

            if (schema.Properties == null) return obj;

            foreach (var property in schema.Properties)
            {
                if (property.Value.Type == JsonObjectType.Object && property.Value.Properties?.Any() == true)
                {
                    obj[property.Key] = CreateDynamicObjectFromSchema(property.Value);
                }
                else if (property.Value.Type == JsonObjectType.Array)
                {
                    obj[property.Key] = new List<object>();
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

        private string ResolveSchemaPath(string schemaPath)
        {
            // Handle relative paths
            if (!schemaPath.StartsWith("http", StringComparison.OrdinalIgnoreCase) &&
                !System.IO.Path.IsPathRooted(schemaPath))
            {
                var basePath = _config["SchemaRegistry:BasePath"] ?? "wwwroot/Schemas";
                return System.IO.Path.Combine(basePath, schemaPath);
            }

            return schemaPath;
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


        public async Task<JsonSchema> GetSchemaForEndpointAsync(string endpoint, string operation = "POST")
        {
            // Map endpoint to schema path
            var schemaPath = endpoint.ToLower() switch
            {
                var s when s.Contains("/auth/login") => "login.req.v1.schema.json",
                var s when s.Contains("/user") && operation == "POST" => "post-user.req.v1.schema.json",
                _ => throw new ArgumentException($"No schema mapping found for endpoint: {endpoint}")
            };

            return await LoadSchemaAsync(schemaPath);
        }

        public async Task<FormFieldDefinition> GetFieldDefinitionAsync(string schemaPath, string fieldPath)
        {
            var schema = await LoadSchemaAsync(schemaPath);
            var fields = await ParseSchemaToFormFieldsAsync(schema);
            return fields.FirstOrDefault(f => f.Path == fieldPath);
        }

        public async Task<List<FormFieldDefinition>> GetEnumOptionsAsync(string enumSchemaPath)
        {
            var schema = await LoadSchemaAsync(enumSchemaPath);
            return await ParseSchemaToFormFieldsAsync(schema);
        }
    }

    public class SchemaLoadException : Exception
    {
        public SchemaLoadException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    public class CustomPropertyNameGenerator : IPropertyNameGenerator
    {
        public string Generate(JsonSchemaProperty property)
        {
            if (property == null)
                throw new ArgumentNullException(nameof(property));

            // Convert property name to PascalCase for C#
            var name = ConvertToPascalCase(property.Name);

            // Handle reserved keywords
            if (IsReservedKeyword(name))
            {
                name = "@" + name;
            }

            return name;
        }

        private string ConvertToPascalCase(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            // Convert snake_case or kebab-case to PascalCase
            var words = input.Split(new[] { '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
            var result = new StringBuilder();

            foreach (var word in words)
            {
                if (word.Length > 0)
                {
                    result.Append(char.ToUpperInvariant(word[0]));
                    if (word.Length > 1)
                    {
                        result.Append(word.Substring(1).ToLowerInvariant());
                    }
                }
            }

            return result.ToString();
        }

        private bool IsReservedKeyword(string name)
        {
            var csharpKeywords = new HashSet<string>
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch",
            "char", "checked", "class", "const", "continue", "decimal", "default",
            "delegate", "do", "double", "else", "enum", "event", "explicit",
            "extern", "false", "finally", "fixed", "float", "for", "foreach",
            "goto", "if", "implicit", "in", "int", "interface", "internal",
            "is", "lock", "long", "namespace", "new", "null", "object",
            "operator", "out", "override", "params", "private", "protected",
            "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
            "sizeof", "stackalloc", "static", "string", "struct", "switch",
            "this", "throw", "true", "try", "typeof", "uint", "ulong",
            "unchecked", "unsafe", "ushort", "using", "virtual", "void",
            "volatile", "while"
        };

            return csharpKeywords.Contains(name.ToLowerInvariant());
        }

        
    }
}
